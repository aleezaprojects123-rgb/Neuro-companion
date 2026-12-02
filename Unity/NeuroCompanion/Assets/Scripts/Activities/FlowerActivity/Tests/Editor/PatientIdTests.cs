// PatientIdTests.cs
// NeuroCompanion — each account has its own patient data.

using NeuroCompanion.Backend;
using NUnit.Framework;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class PatientIdTests
    {
        [Test]
        public void EachAccountGetsItsOwnPatient()
        {
            string a = ActivityResultsClient.PatientIdFor(new UserProfileDto { user_id = "abc-123" });
            string b = ActivityResultsClient.PatientIdFor(new UserProfileDto { user_id = "xyz-789" });

            Assert.AreEqual("user-abc-123", a);
            Assert.AreEqual("user-xyz-789", b);
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void ALinkedPatientIsUsedWhenSet()
        {
            Assert.AreEqual("patient_042", ActivityResultsClient.PatientIdFor(
                new UserProfileDto { user_id = "abc", patient_association = " patient_042 " }));
            Assert.AreEqual("p7", ActivityResultsClient.PatientIdFor(
                new UserProfileDto { user_id = "abc", patient_association = "x", patient_id = "p7" }));
        }

        [Test]
        public void NoAccountMeansNoAccountPatient()
        {
            Assert.IsNull(ActivityResultsClient.PatientIdFor(null));
            Assert.IsNull(ActivityResultsClient.PatientIdFor(new UserProfileDto()));
        }
    }
}
