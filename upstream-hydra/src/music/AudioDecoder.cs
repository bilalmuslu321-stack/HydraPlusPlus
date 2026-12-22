using NAudio.Wave;
using System;
using System.IO;

namespace HydraMenu.music
{
	// Decodes an audio file to raw float samples with NAudio, so the result can be pushed into
	// a Unity AudioClip.
	//
	// This is the same approach OnyxMenu (Veltrix-s/OnyxMenu) uses and it is the only one that
	// works in Among Us IL2CPP:
	//   - Unity cannot load files at runtime (DownloadHandlerAudioClip is missing from the
	//     interop assemblies -> "Method not found").
	//   - MCI/winmm cannot open m4a (no DirectShow AAC decoder on modern Windows).
	// wav uses WaveFileReader (pure managed, NAudio.Core) and everything else uses Windows
	// Media Foundation (NAudio.Wasapi: mp3 + AAC decoders are part of Windows).
	//
	// Decoding is done on a worker thread by the caller (MusicPlayer), never in OnGUI.
	internal static class AudioDecoder
	{
		private const int MaxSamples = 44100 * 2 * 60 * 60; // 1 hour of stereo, safety cap

		public sealed class Result
		{
			public float[] Samples;
			public int Channels;
			public int Frequency;
			public string Error;
		}

		public static Result Decode(string path)
		{
			Result result = new Result();

			try
			{
				using(WaveStream reader = Open(path))
				{
					if(reader == null)
					{
						result.Error = "unsupported format";

						return result;
					}

					ISampleProvider provider = reader.ToSampleProvider();
					WaveFormat format = provider.WaveFormat;

					result.Channels = Math.Max(1, format.Channels);
					result.Frequency = Math.Max(8000, format.SampleRate);

					int blockSize = result.Channels * 16384;
					float[] buffer = new float[blockSize];

					float[] data = new float[result.Frequency * result.Channels * 20]; // ~20s to start
					int count = 0;
					int read;

					while((read = provider.Read(buffer, 0, blockSize)) > 0)
					{
						if(count + read > MaxSamples)
						{
							Hydra.Log?.LogWarning("[Music] track is too long, cutting it at the safety cap");
							break;
						}

						if(count + read > data.Length) Array.Resize(ref data, Math.Max(data.Length * 2, count + read));

						Array.Copy(buffer, 0, data, count, read);
						count += read;
					}

					if(count <= 0)
					{
						result.Error = "no audio data";

						return result;
					}

					Array.Resize(ref data, count);
					result.Samples = data;
				}
			}
			catch(Exception exception)
			{
				result.Error = $"{exception.GetType().Name}: {exception.Message}";
			}

			return result;
		}

		private static WaveStream Open(string path)
		{
			string extension = Path.GetExtension(path);

			if(extension != null) extension = extension.ToLowerInvariant();

			// wav is a plain RIFF container: WaveFileReader (NAudio.Core) needs nothing else.
			// Everything else - mp3, m4a, mp4, aac, wma and extension-less files - goes through
			// Windows Media Foundation (NAudio.Wasapi), which has mp3 and AAC decoders built in.
			// Mp3FileReader is deliberately NOT used: it lives in the NAudio meta assembly,
			// which is not referenced here.
			if(extension == ".wav") return new WaveFileReader(path);

			return new MediaFoundationReader(path);
		}
	}
}
