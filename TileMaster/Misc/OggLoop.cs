using System;
using System.IO;
using NVorbis;

namespace TileMaster.Misc
{
    /// <summary>Decodes an .ogg file bit by bit, as 16-bit samples. After the end it goes on from the start, without a gap.</summary>
    public sealed class OggLoop : IDisposable
    {
        private readonly VorbisReader reader;
        private float[] samples = Array.Empty<float>();

        public int SampleRate => reader.SampleRate;
        public int Channels => reader.Channels;

        /// <param name="stream">The file. It is closed along with this.</param>
        public OggLoop(Stream stream)
        {
            reader = new VorbisReader(stream, true);
        }

        /// <summary>Fills the whole buffer with the sound that follows. Its size has to be a multiple of 2 bytes per channel.</summary>
        public void Read(byte[] buffer)
        {
            int count = buffer.Length / 2;
            if (samples.Length < count) samples = new float[count];

            int read = 0;
            bool isAtStart = false;
            while (read < count)
            {
                int added = reader.ReadSamples(samples, read, count - read);
                read += added;
                if (added > 0)
                {
                    isAtStart = false;
                    continue;
                }
                if (isAtStart) throw new InvalidDataException("The .ogg file has no sound.");
                reader.SeekTo(0);
                isAtStart = true;
            }

            for (int i = 0; i < count; i++)
            {
                short sample = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                buffer[i * 2] = (byte)sample;
                buffer[i * 2 + 1] = (byte)(sample >> 8);
            }
        }

        public void Dispose() => reader.Dispose();
    }
}
