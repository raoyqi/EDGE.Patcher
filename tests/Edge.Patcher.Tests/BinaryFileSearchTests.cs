using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Edge.Patcher.Tests
{
	public class BinaryFileSearchTests : IDisposable
	{
		private readonly string _tempFile;

		public BinaryFileSearchTests()
		{
			_tempFile = Path.Combine(Path.GetTempPath(), "edge_patcher_test_" + Guid.NewGuid().ToString("N") + ".bin");
		}

		public void Dispose()
		{
			if (File.Exists(_tempFile))
			{
				File.Delete(_tempFile);
			}
		}

		private static Dictionary<string, BinaryDescriptor> Descriptor(string name, byte[] key, byte[] value)
		{
			return new Dictionary<string, BinaryDescriptor>
			{
				{ name, new BinaryDescriptor { Key = key, Value = value } },
			};
		}

		[Fact]
		public void FindReferences_ReturnsEmpty_WhenItemsNull()
		{
			File.WriteAllBytes(_tempFile, new byte[] { 0x01, 0x02, 0x03 });
			var search = new BinaryFileSearch(_tempFile);

			var results = search.FindReferences(null);

			Assert.Empty(results);
		}

		[Fact]
		public void FindReferences_ReturnsEmpty_WhenItemsEmpty()
		{
			File.WriteAllBytes(_tempFile, new byte[] { 0x01, 0x02, 0x03 });
			var search = new BinaryFileSearch(_tempFile);

			var results = search.FindReferences(new Dictionary<string, BinaryDescriptor>());

			Assert.Empty(results);
		}

		[Fact]
		public void FindReferences_LocatesKeyPattern_AtCorrectOffset()
		{
			byte[] key = { 0x11, 0x22, 0x33 };
			byte[] value = { 0x44, 0x55 };
			// key starts at offset 2, value pattern absent from the file.
			byte[] content = { 0x00, 0x00, 0x11, 0x22, 0x33, 0x00, 0x00 };
			File.WriteAllBytes(_tempFile, content);

			var search = new BinaryFileSearch(_tempFile);
			var results = search.FindReferences(Descriptor("patch", key, value));

			var keyHit = Assert.Single(results, r => r.Key == "patch");
			Assert.Equal(2, keyHit.Value);
		}

		[Fact]
		public void FindReferences_LocatesBothKeyAndValuePatterns()
		{
			byte[] key = { 0xAA, 0xBB };
			byte[] value = { 0xCC, 0xDD };
			// key at offset 1, value at offset 5.
			byte[] content = { 0x00, 0xAA, 0xBB, 0x00, 0x00, 0xCC, 0xDD, 0x00 };
			File.WriteAllBytes(_tempFile, content);

			var search = new BinaryFileSearch(_tempFile);
			var results = search.FindReferences(Descriptor("patch", key, value));

			var keyHit = Assert.Single(results, r => r.Key == "patch");
			Assert.Equal(1, keyHit.Value);

			var valueHit = Assert.Single(results, r => r.Key == "patch (Value)");
			Assert.Equal(5, valueHit.Value);
		}

		[Fact]
		public void FindReferences_FindsMultipleOccurrencesOfKey()
		{
			byte[] key = { 0x90, 0x90 };
			byte[] value = { 0x12, 0x34 };
			// key at offsets 0 and 4; value absent.
			byte[] content = { 0x90, 0x90, 0x00, 0x00, 0x90, 0x90 };
			File.WriteAllBytes(_tempFile, content);

			var search = new BinaryFileSearch(_tempFile);
			var results = search.FindReferences(Descriptor("nop", key, value));

			var offsets = results.Where(r => r.Key == "nop").Select(r => r.Value).OrderBy(v => v).ToList();
			Assert.Equal(new long[] { 0, 4 }, offsets);
		}

		[Fact]
		public void FindReferences_ReturnsEmpty_WhenPatternsAbsent()
		{
			byte[] key = { 0xDE, 0xAD };
			byte[] value = { 0xBE, 0xEF };
			byte[] content = { 0x01, 0x02, 0x03, 0x04, 0x05 };
			File.WriteAllBytes(_tempFile, content);

			var search = new BinaryFileSearch(_tempFile);
			var results = search.FindReferences(Descriptor("missing", key, value));

			Assert.Empty(results);
		}
	}
}
