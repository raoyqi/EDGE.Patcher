using System;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;

namespace Edge.Patcher.Tests
{
	/// <summary>
	/// Exercises <see cref="PeHeaderReader"/> against synthetic, minimal PE images
	/// written to a temp file. The images contain just enough structure (DOS header,
	/// NT signature, file header, optional header, optional section headers) for the
	/// reader's constructor and public surface to be validated without a real binary.
	/// </summary>
	public class PeHeaderReaderTests : IDisposable
	{
		private const int DosHeaderSize = 64;          // Marshal.SizeOf(IMAGE_DOS_HEADER)
		private const int ELfanewOffset = 60;          // offset of e_lfanew inside the DOS header
		private const int NtOffset = DosHeaderSize;    // NT headers immediately follow the DOS header
		private const int FileHeaderOffset = NtOffset + 4;         // after the 4-byte PE signature
		private const int OptionalHeaderOffset = FileHeaderOffset + 20; // IMAGE_FILE_HEADER is 20 bytes

		private const ushort IMAGE_FILE_32BIT_MACHINE = 0x0100;

		private readonly string _tempFile;

		public PeHeaderReaderTests()
		{
			_tempFile = Path.Combine(Path.GetTempPath(), "edge_patcher_pe_" + Guid.NewGuid().ToString("N") + ".bin");
		}

		public void Dispose()
		{
			if (File.Exists(_tempFile))
			{
				File.Delete(_tempFile);
			}
		}

		private static int OptionalHeaderSize(bool is32Bit)
		{
			return Marshal.SizeOf(is32Bit
				? typeof(PeHeaderReader.IMAGE_OPTIONAL_HEADER32)
				: typeof(PeHeaderReader.IMAGE_OPTIONAL_HEADER64));
		}

		private byte[] BuildPe(bool is32Bit, uint timeDateStamp, string[] sectionNames = null)
		{
			sectionNames = sectionNames ?? Array.Empty<string>();
			int optSize = OptionalHeaderSize(is32Bit);
			int sectionOffset = OptionalHeaderOffset + optSize;
			int total = sectionOffset + sectionNames.Length * 40;

			byte[] buffer = new byte[total];

			// DOS header: only e_lfanew is consumed by the reader.
			WriteUInt32(buffer, ELfanewOffset, NtOffset);

			// NT signature "PE\0\0".
			buffer[NtOffset] = (byte)'P';
			buffer[NtOffset + 1] = (byte)'E';

			// IMAGE_FILE_HEADER.
			WriteUInt16(buffer, FileHeaderOffset + 2, (ushort)sectionNames.Length);   // NumberOfSections
			WriteUInt32(buffer, FileHeaderOffset + 4, timeDateStamp);                  // TimeDateStamp
			WriteUInt16(buffer, FileHeaderOffset + 16, (ushort)optSize);               // SizeOfOptionalHeader
			ushort characteristics = is32Bit ? IMAGE_FILE_32BIT_MACHINE : (ushort)0;
			WriteUInt16(buffer, FileHeaderOffset + 18, characteristics);              // Characteristics

			// Optional header magic (informational; the reader keys off Characteristics).
			WriteUInt16(buffer, OptionalHeaderOffset, is32Bit ? (ushort)0x10B : (ushort)0x20B);
			// Import/Delay data directories are left zeroed so those sections are skipped.

			// Section headers: only the 8-byte name is populated; other fields stay zero.
			for (int i = 0; i < sectionNames.Length; i++)
			{
				int off = sectionOffset + i * 40;
				byte[] name = System.Text.Encoding.ASCII.GetBytes(sectionNames[i]);
				Array.Copy(name, 0, buffer, off, Math.Min(8, name.Length));
			}

			return buffer;
		}

		private static void WriteUInt16(byte[] buffer, int offset, ushort value)
		{
			buffer[offset] = (byte)(value & 0xFF);
			buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
		}

		private static void WriteUInt32(byte[] buffer, int offset, uint value)
		{
			buffer[offset] = (byte)(value & 0xFF);
			buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
			buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
			buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
		}

		[Fact]
		public void Constructor_Parses32BitHeader()
		{
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: true, timeDateStamp: 0));

			var reader = new PeHeaderReader(_tempFile);

			Assert.True(reader.Is32BitHeader);
			Assert.Empty(reader.ImageSectionHeaders);
			Assert.Empty(reader.ImportName2FileOffset);
			Assert.Empty(reader.DelayLoadName2FileOffset);
		}

		[Fact]
		public void Constructor_Parses64BitHeader()
		{
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: false, timeDateStamp: 0));

			var reader = new PeHeaderReader(_tempFile);

			Assert.False(reader.Is32BitHeader);
			Assert.Empty(reader.ImageSectionHeaders);
		}

		[Fact]
		public void FileHeader_ExposesNumberOfSectionsAndTimeStamp()
		{
			const uint stamp = 1_700_000_000; // seconds since 1970-01-01
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: true, timeDateStamp: stamp));

			var reader = new PeHeaderReader(_tempFile);

			Assert.Equal((ushort)0, reader.FileHeader.NumberOfSections);
			Assert.Equal(stamp, reader.FileHeader.TimeDateStamp);
		}

		[Fact]
		public void TimeStamp_ConvertsUnixSecondsToLocalDateTime()
		{
			const uint stamp = 1_700_000_000;
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: true, timeDateStamp: stamp));

			var reader = new PeHeaderReader(_tempFile);

			DateTime expectedUtcBased = new DateTime(1970, 1, 1, 0, 0, 0).AddSeconds(stamp);
			expectedUtcBased += TimeZone.CurrentTimeZone.GetUtcOffset(expectedUtcBased);

			Assert.Equal(expectedUtcBased, reader.TimeStamp);
		}

		[Fact]
		public void ReadsSectionHeaders_AndExposesSectionName()
		{
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: true, timeDateStamp: 0, sectionNames: new[] { ".text" }));

			var reader = new PeHeaderReader(_tempFile);

			var section = Assert.Single(reader.ImageSectionHeaders);
			Assert.Equal(".text", section.Section.TrimEnd('\0'));
		}

		[Fact]
		public void OptionalHeaderField2FileOffset_MatchesMarshalLayout_For32Bit()
		{
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: true, timeDateStamp: 0));

			var reader = new PeHeaderReader(_tempFile);

			long fieldOffset = (long)Marshal.OffsetOf(typeof(PeHeaderReader.IMAGE_OPTIONAL_HEADER32), "ImportTable");
			long expected = NtOffset + Marshal.SizeOf(typeof(PeHeaderReader.IMAGE_FILE_HEADER)) + 4 + fieldOffset;

			Assert.Equal(expected, reader.OptionalHeaderField2FileOffset("ImportTable"));
		}

		[Fact]
		public void OptionalHeaderField2FileOffset_MatchesMarshalLayout_For64Bit()
		{
			File.WriteAllBytes(_tempFile, BuildPe(is32Bit: false, timeDateStamp: 0));

			var reader = new PeHeaderReader(_tempFile);

			long fieldOffset = (long)Marshal.OffsetOf(typeof(PeHeaderReader.IMAGE_OPTIONAL_HEADER64), "CertificateTable");
			long expected = NtOffset + Marshal.SizeOf(typeof(PeHeaderReader.IMAGE_FILE_HEADER)) + 4 + fieldOffset;

			Assert.Equal(expected, reader.OptionalHeaderField2FileOffset("CertificateTable"));
		}

		[Fact]
		public void Constructor_Throws_WhenFileMissing()
		{
			string missing = Path.Combine(Path.GetTempPath(), "edge_patcher_missing_" + Guid.NewGuid().ToString("N") + ".bin");

			Assert.Throws<FileNotFoundException>(() => new PeHeaderReader(missing));
		}
	}
}
