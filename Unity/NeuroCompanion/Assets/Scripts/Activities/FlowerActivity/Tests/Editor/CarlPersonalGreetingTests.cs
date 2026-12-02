// CarlPersonalGreetingTests.cs
// NeuroCompanion — Carl welcomes the signed-in person by name.

using System;
using System.IO;
using NeuroCompanion.Carl;
using NUnit.Framework;

namespace NeuroCompanion.Activities.Flower.Tests
{
    public class CarlPersonalGreetingTests
    {
        [TestCase("aleeza", "Aleeza")]
        [TestCase("  Fatima  ", "Fatima")]
        [TestCase("Professor Hassan", "Professor Hassan")]
        [TestCase("Eleanor Vance, RN", "Eleanor Vance")]
        [TestCase("sarah   connor", "Sarah Connor")]
        public void UsesTheAccountName(string fullName, string expected)
        {
            Assert.AreEqual(expected, CarlPersonalGreeting.GreetingName(fullName));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("1234 <>")]
        public void NoUsableNameMeansTheUsualWelcome(string fullName)
        {
            Assert.IsNull(CarlPersonalGreeting.GreetingName(fullName));
        }

        [Test]
        public void ReadsTheVoiceAudio()
        {
            const int rate = 22050;
            short[] pcm = { 0, 16384, -16384, 32767 };
            byte[] wav = MakeWav(pcm, rate);

            var clip = CarlPersonalGreeting.WavToClip(wav, "test");
            Assert.IsNotNull(clip);
            Assert.AreEqual(rate, clip.frequency);
            Assert.AreEqual(1, clip.channels);
            Assert.AreEqual(pcm.Length, clip.samples);

            var data = new float[pcm.Length];
            clip.GetData(data, 0);
            Assert.AreEqual(0.5f, data[1], 1e-4f);
            Assert.AreEqual(-0.5f, data[2], 1e-4f);
            UnityEngine.Object.DestroyImmediate(clip);
        }

        [Test]
        public void BadAudioIsIgnored()
        {
            Assert.IsNull(CarlPersonalGreeting.WavToClip(null, "x"));
            Assert.IsNull(CarlPersonalGreeting.WavToClip(new byte[10], "x"));
        }

        private static byte[] MakeWav(short[] pcm, int rate)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + pcm.Length * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                w.Write(pcm.Length * 2);
                foreach (short s in pcm) w.Write(s);
                return ms.ToArray();
            }
        }
    }
}
