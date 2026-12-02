"""Tests for flower activity results and weekly/monthly progress."""

import os
import sys
import tempfile
import unittest
from pathlib import Path

BACKEND_DIR = str(Path(__file__).resolve().parent.parent)
if BACKEND_DIR not in sys.path:
    sys.path.insert(0, BACKEND_DIR)

from fastapi.testclient import TestClient

import api.routes.activity_results as results
from main import app


class FlowerActivityResultsTests(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self._old_path = results.DB_PATH
        results.DB_PATH = os.path.join(self._tmp.name, "test.db")
        self.client = TestClient(app)

    def tearDown(self):
        results.DB_PATH = self._old_path
        self._tmp.cleanup()

    def post(self, outcome, attempts=0, hint=False, patient="p_test", flower="pink_rose"):
        return self.client.post("/api/v1/activity/flower-results", json={
            "patient_id": patient, "flower_id": flower, "outcome": outcome,
            "incorrect_attempts": attempts, "hint_requested": hint})

    def progress(self, period="weekly", patient="p_test"):
        r = self.client.get("/api/v1/activity/flower-progress", params={"patient_id": patient, "period": period})
        self.assertEqual(r.status_code, 200)
        return r.json()

    def test_scores_per_outcome(self):
        self.assertEqual(self.post("correct").json()["score"], 100.0)
        self.assertEqual(self.post("correct", attempts=1).json()["score"], 75.0)
        self.assertEqual(self.post("correct", hint=True).json()["score"], 75.0)
        self.assertEqual(self.post("revealed", attempts=2).json()["score"], 0.0)
        self.assertIsNone(self.post("skipped").json()["score"])

    def test_empty_progress(self):
        data = self.progress()
        self.assertEqual(len(data["buckets"]), 7)
        self.assertTrue(all(b["score"] is None for b in data["buckets"]))
        self.assertIsNone(data["overall_score"])
        self.assertEqual(len(self.progress("monthly")["buckets"]), 4)

    def test_today_is_the_last_bucket_and_averages(self):
        self.post("correct")
        self.post("revealed", attempts=2)
        self.post("skipped")
        data = self.progress()
        today = data["buckets"][-1]
        self.assertEqual(today["flowers_answered"], 2)
        self.assertEqual(today["score"], 50.0)
        self.assertEqual(data["named_correctly"], 1)
        self.assertEqual(self.progress("monthly")["buckets"][-1]["score"], 50.0)

    def test_one_more_correct_answer_raises_the_score_a_little(self):
        for _ in range(3):
            self.post("correct")
        self.post("revealed", attempts=2)
        before = self.progress()["overall_score"]
        self.post("correct")
        after = self.progress()["overall_score"]
        self.assertGreater(after, before)
        self.assertLess(after - before, 10)

    def test_patients_are_kept_apart(self):
        self.post("correct", patient="a")
        self.assertIsNone(self.progress(patient="b")["overall_score"])

    def test_assistance_summary_counts_approved_actions(self):
        import sqlite3
        empty = self.client.get("/api/v1/activity/assistance-summary", params={"patient_id": "p_test"}).json()
        self.assertEqual(empty["decisions"], 0)
        from ml.assistance.persistence import AssistanceDecisionRepository
        repo = AssistanceDecisionRepository(results.DB_PATH)  # creates the decisions table in the test database
        del repo
        import gc; gc.collect()
        from datetime import datetime, timezone
        now = datetime.now(timezone.utc).isoformat()
        conn = sqlite3.connect(results.DB_PATH)
        with conn:
            for i, (strategy, act) in enumerate([("AS01_REPEAT_INSTRUCTION", 1), ("AS01_REPEAT_INSTRUCTION", 1), ("AS08_BREAK_PAUSE", 1), (None, 0)]):
                conn.execute("INSERT INTO assistance_runtime_decisions (decision_id, request_id, patient_id, session_id, runtime_status, "
                             "decision_status, selected_strategy_id, decision_reason, policy_rules_applied, caregiver_control_applied, "
                             "patient_choice_required, patient_choice_status, requires_carl_action, created_at) "
                             "VALUES (?, 'r', 'p_test', 's', 'X', 'X', ?, 'x', '[]', 0, 0, 'x', ?, ?)", (f"d{i}", strategy, act, now))
        conn.close()
        data = self.client.get("/api/v1/activity/assistance-summary", params={"patient_id": "p_test"}).json()
        self.assertEqual(data["decisions"], 4)
        self.assertEqual(data["assistance_given"], {"AS01_REPEAT_INSTRUCTION": 2, "AS08_BREAK_PAUSE": 1})

    def test_invalid_input_is_rejected(self):
        self.assertEqual(self.post("guessed").status_code, 422)
        r = self.client.post("/api/v1/activity/flower-results", json={"patient_id": "", "flower_id": "x", "outcome": "correct"})
        self.assertEqual(r.status_code, 422)


if __name__ == "__main__":
    unittest.main()
