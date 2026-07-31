using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Edge.Patcher.Tests
{
	public class HelpersTests
	{
		#region SearchBytes

		[Fact]
		public void SearchBytes_ReturnsIndex_WhenNeedleFound()
		{
			byte[] haystack = { 0x00, 0x11, 0x22, 0x33, 0x44 };
			byte[] needle = { 0x22, 0x33 };

			int index = haystack.SearchBytes(0, needle, haystack.Length);

			Assert.Equal(2, index);
		}

		[Fact]
		public void SearchBytes_ReturnsMinusOne_WhenNeedleAbsent()
		{
			byte[] haystack = { 0x00, 0x11, 0x22 };
			byte[] needle = { 0xAB, 0xCD };

			int index = haystack.SearchBytes(0, needle, haystack.Length);

			Assert.Equal(-1, index);
		}

		[Fact]
		public void SearchBytes_TreatsFFInNeedleAsWildcard()
		{
			byte[] haystack = { 0x10, 0x20, 0x30, 0x40 };
			// 0xFF acts as a "match anything" placeholder.
			byte[] needle = { 0xFF, 0x30 };

			int index = haystack.SearchBytes(0, needle, haystack.Length);

			Assert.Equal(1, index);
		}

		[Fact]
		public void SearchBytes_HonoursStartIndex_SkippingEarlierMatch()
		{
			byte[] haystack = { 0xAA, 0xBB, 0xAA, 0xBB };
			byte[] needle = { 0xAA, 0xBB };

			int index = haystack.SearchBytes(1, needle, haystack.Length);

			Assert.Equal(2, index);
		}

		[Fact]
		public void SearchBytes_HonoursHaystackSize_IgnoringTrailingBytes()
		{
			byte[] haystack = { 0x01, 0x02, 0x03, 0x04 };
			byte[] needle = { 0x03, 0x04 };

			// Restrict the searchable window so the match at index 2 is out of range.
			int index = haystack.SearchBytes(0, needle, 3);

			Assert.Equal(-1, index);
		}

		[Fact]
		public void SearchBytes_FindsNeedleAtStart()
		{
			byte[] haystack = { 0x7F, 0x45, 0x4C, 0x46 };
			byte[] needle = { 0x7F, 0x45 };

			int index = haystack.SearchBytes(0, needle, haystack.Length);

			Assert.Equal(0, index);
		}

		#endregion

		#region AppendDirectorySeparatorChar

		[Fact]
		public void AppendDirectorySeparatorChar_AddsSeparator_ForDirectoryWithoutTrailingSlash()
		{
			string input = "folder" + Path.DirectorySeparatorChar + "sub";

			string result = Helpers.AppendDirectorySeparatorChar(input);

			Assert.Equal(input + Path.DirectorySeparatorChar, result);
		}

		[Fact]
		public void AppendDirectorySeparatorChar_NoChange_WhenTrailingSlashPresent()
		{
			string input = "folder" + Path.DirectorySeparatorChar;

			string result = Helpers.AppendDirectorySeparatorChar(input);

			Assert.Equal(input, result);
		}

		[Fact]
		public void AppendDirectorySeparatorChar_NoChange_WhenPathHasExtension()
		{
			string input = "file.txt";

			string result = Helpers.AppendDirectorySeparatorChar(input);

			Assert.Equal(input, result);
		}

		#endregion

		#region GetRelativePath

		[Fact]
		public void GetRelativePath_ThrowsArgumentNullException_WhenFromPathEmpty()
		{
			Assert.Throws<ArgumentNullException>(() => "".GetRelativePath("/some/path/file.txt"));
		}

		[Fact]
		public void GetRelativePath_ThrowsArgumentNullException_WhenToPathEmpty()
		{
			Assert.Throws<ArgumentNullException>(() => "/some/path/".GetRelativePath(""));
		}

		[Fact]
		public void GetRelativePath_ThrowsArgumentNullException_WhenToPathNull()
		{
			Assert.Throws<ArgumentNullException>(() => "/some/path/".GetRelativePath(null));
		}

		[Fact]
		public void GetRelativePath_ComputesRelativePathBetweenDirectories()
		{
			string from = "/opt/app/";
			string to = "/opt/app/data/config.bin";

			string result = from.GetRelativePath(to);

			Assert.Equal("data/config.bin", result.Replace('\\', '/'));
		}

		[Fact]
		public void GetRelativePath_WalksUpDirectories()
		{
			string from = "/opt/app/bin/";
			string to = "/opt/app/config.bin";

			string result = from.GetRelativePath(to).Replace('\\', '/');

			Assert.Equal("../config.bin", result);
		}

		#endregion

		#region ContainsFile

		[Fact]
		public void ContainsFile_ReturnsFalse_WhenDictionaryNull()
		{
			Dictionary<string, string> data = null;

			Assert.False(data.ContainsFile("anything"));
		}

		[Fact]
		public void ContainsFile_ReturnsFalse_WhenDictionaryEmpty()
		{
			var data = new Dictionary<string, string>();

			Assert.False(data.ContainsFile("anything"));
		}

		[Fact]
		public void ContainsFile_MatchesKey_CaseInsensitively()
		{
			var data = new Dictionary<string, string> { { "Kernel32.dll", "api-ms.dll" } };

			Assert.True(data.ContainsFile("KERNEL32.DLL"));
		}

		[Fact]
		public void ContainsFile_MatchesValue_CaseInsensitively()
		{
			var data = new Dictionary<string, string> { { "kernel32.dll", "API-MS.dll" } };

			Assert.True(data.ContainsFile("api-ms.dll"));
		}

		[Fact]
		public void ContainsFile_ReturnsFalse_WhenNoMatch()
		{
			var data = new Dictionary<string, string> { { "kernel32.dll", "api-ms.dll" } };

			Assert.False(data.ContainsFile("user32.dll"));
		}

		#endregion
	}
}
