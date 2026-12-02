"""
activity_results.py - Flower activity results and progress (NeuroCompanion)

Endpoints:
    POST /api/v1/activity/flower-results   - record the outcome for one flower
    GET  /api/v1/activity/flower-progress  - weekly or monthly scores for a patient
    GET  /api/v1/activity/assistance-summary - assistance strategies approved for a patient

Each flower the patient is asked about gets one result. Scores reflect what the
patient actually did:
    named correctly first time, without a hint   -> 100
    named correctly after a clue or hint        ->  75
    revealed by Carl (or asked for the answer)  ->   0
    skipped                                     -> not scored
A period's score is the average of its scored flowers, so one answer moves it a
little. These are activity scores, not a clinical measure.

No audio or transcripts are stored: only the flower, the outcome and counts.
"""

from __future__ import annotations

import os
import sqlite3
from contextlib import contextmanager
from datetime import datetime, timedelta, timezone
from typing import List, Literal, Optional

from fastapi import APIRouter, Query
from pydantic import BaseModel, Field

from telemetry.database import DEFAULT_DB_PATH

activity_router = APIRouter(prefix="/api/v1/activity", tags=["Flower Activity Results"])

# Tests point this at a temporary file.
DB_PATH = DEFAULT_DB_PATH

SCORE_FIRST_TRY = 100.0
SCORE_AFTER_HELP = 75.0
SCORE_REVEALED = 0.0


@contextmanager
def _connect():
    """Opens the database, commits on success and always closes the connection."""
    conn = _open()
    try:
        yield conn
        conn.commit()
    finally:
        conn.close()


def _open() -> sqlite3.Connection:
    os.makedirs(os.path.dirname(os.path.abspath(DB_PATH)), exist_ok=True)
    conn = sqlite3.connect(DB_PATH, timeout=30.0)
    conn.row_factory = sqlite3.Row
    conn.execute(
        """
        CREATE TABLE IF NOT EXISTS flower_activity_results (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            patient_id TEXT NOT NULL,
            flower_id TEXT NOT NULL,
            outcome TEXT NOT NULL,
            incorrect_attempts INTEGER NOT NULL DEFAULT 0,
            hint_requested INTEGER NOT NULL DEFAULT 0,
            recorded_at TEXT NOT NULL
        )
        """
    )
    conn.execute(
        "CREATE INDEX IF NOT EXISTS idx_flower_results_patient ON flower_activity_results(patient_id, recorded_at)"
    )
    return conn


def score_for(outcome: str, incorrect_attempts: int, hint_requested: bool) -> Optional[float]:
    """Score for one flower, or None when it does not count (skipped)."""
    if outcome == "correct":
        return SCORE_FIRST_TRY if incorrect_attempts == 0 and not hint_requested else SCORE_AFTER_HELP
    if outcome == "revealed":
        return SCORE_REVEALED
    return None


class FlowerResultRequest(BaseModel):
    patient_id: str = Field(..., min_length=1, max_length=100)
    flower_id: str = Field(..., min_length=1, max_length=50)
    outcome: Literal["correct", "revealed", "skipped"]
    incorrect_attempts: int = Field(0, ge=0, le=10)
    hint_requested: bool = False


class FlowerResultResponse(BaseModel):
    recorded: bool
    score: Optional[float]


class ProgressBucket(BaseModel):
    label: str
    score: Optional[float] = Field(None, description="Average score 0-100, or null when nothing was scored")
    flowers_answered: int


class FlowerProgressResponse(BaseModel):
    patient_id: str
    period: str
    buckets: List[ProgressBucket]
    overall_score: Optional[float]
    flowers_answered: int
    named_correctly: int


@activity_router.post("/flower-results", response_model=FlowerResultResponse)
async def record_flower_result(req: FlowerResultRequest) -> FlowerResultResponse:
    with _connect() as conn:
        conn.execute(
            "INSERT INTO flower_activity_results (patient_id, flower_id, outcome, incorrect_attempts, hint_requested, recorded_at) "
            "VALUES (?, ?, ?, ?, ?, ?)",
            (req.patient_id.strip(), req.flower_id.strip(), req.outcome, req.incorrect_attempts,
             1 if req.hint_requested else 0, datetime.now(timezone.utc).isoformat()),
        )
    return FlowerResultResponse(recorded=True, score=score_for(req.outcome, req.incorrect_attempts, req.hint_requested))


def _local(iso: str) -> datetime:
    return datetime.fromisoformat(iso).astimezone()


@activity_router.get("/flower-progress", response_model=FlowerProgressResponse)
async def flower_progress(
    patient_id: str = Query(..., min_length=1, max_length=100),
    period: Literal["weekly", "monthly"] = "weekly",
) -> FlowerProgressResponse:
    now = datetime.now().astimezone()
    today = now.replace(hour=0, minute=0, second=0, microsecond=0)

    if period == "weekly":
        # The last 7 days, oldest first, labelled by weekday.
        starts = [today - timedelta(days=6 - i) for i in range(7)]
        span = timedelta(days=1)
        labels = [d.strftime("%a") for d in starts]
    else:
        # The last 4 weeks, oldest first, ending today.
        starts = [today - timedelta(days=27 - 7 * i) for i in range(4)]
        span = timedelta(days=7)
        labels = [f"Wk {i + 1}" for i in range(4)]

    window_start = starts[0]
    with _connect() as conn:
        rows = conn.execute(
            "SELECT outcome, incorrect_attempts, hint_requested, recorded_at FROM flower_activity_results "
            "WHERE patient_id = ? AND recorded_at >= ?",
            (patient_id.strip(), window_start.astimezone(timezone.utc).isoformat()),
        ).fetchall()

    sums = [0.0] * len(starts)
    counts = [0] * len(starts)
    answered = 0
    correct = 0
    for r in rows:
        score = score_for(r["outcome"], r["incorrect_attempts"], bool(r["hint_requested"]))
        if score is None:
            continue
        when = _local(r["recorded_at"])
        for i, start in enumerate(starts):
            if start <= when < start + span:
                sums[i] += score
                counts[i] += 1
                answered += 1
                correct += 1 if r["outcome"] == "correct" else 0
                break

    buckets = [
        ProgressBucket(label=labels[i], score=round(sums[i] / counts[i], 1) if counts[i] else None, flowers_answered=counts[i])
        for i in range(len(starts))
    ]
    overall = round(sum(sums) / answered, 1) if answered else None
    return FlowerProgressResponse(
        patient_id=patient_id.strip(), period=period, buckets=buckets,
        overall_score=overall, flowers_answered=answered, named_correctly=correct,
    )


# ---------------------------------------------------------------------------
# Assistance given during activities (read-only summary for the caregiver dashboard)
# ---------------------------------------------------------------------------

class AssistanceSummaryResponse(BaseModel):
    patient_id: str
    period: str
    decisions: int = Field(..., description="Assistance evaluations made in the period")
    assistance_given: dict = Field(..., description="Count of approved Carl actions by strategy id (AS01-AS10)")


@activity_router.get("/assistance-summary", response_model=AssistanceSummaryResponse)
async def assistance_summary(
    patient_id: str = Query(..., min_length=1, max_length=100),
    period: Literal["weekly", "monthly"] = "weekly",
) -> AssistanceSummaryResponse:
    """Counts the assistance strategies the runtime approved for this patient (last 7 or 28 days)."""
    since = datetime.now(timezone.utc) - timedelta(days=7 if period == "weekly" else 28)
    given: dict = {}
    decisions = 0
    with _connect() as conn:
        try:
            rows = conn.execute(
                "SELECT selected_strategy_id, requires_carl_action FROM assistance_runtime_decisions "
                "WHERE patient_id = ? AND created_at >= ?",
                (patient_id.strip(), since.isoformat()),
            ).fetchall()
        except sqlite3.OperationalError:
            rows = []  # no assistance has been evaluated yet
    for r in rows:
        decisions += 1
        if r["requires_carl_action"] and r["selected_strategy_id"]:
            given[r["selected_strategy_id"]] = given.get(r["selected_strategy_id"], 0) + 1
    return AssistanceSummaryResponse(patient_id=patient_id.strip(), period=period, decisions=decisions, assistance_given=given)
