using System.Collections.Generic;
using Xunit;

namespace Edge.Patcher.Tests
{
	public class ModelsTests
	{
		[Fact]
		public void BinaryDescriptor_Defaults_AreReferencesAndBoth()
		{
			var descriptor = new BinaryDescriptor();

			Assert.Equal(UpdateType.References, descriptor.UpdateType);
			Assert.Equal(ArchTypeE.Both, descriptor.ArchType);
			Assert.Null(descriptor.Key);
			Assert.Null(descriptor.Value);
		}

		[Fact]
		public void BinaryDescriptor_StoresAssignedValues()
		{
			byte[] key = { 0x01, 0x02 };
			byte[] value = { 0x03, 0x04 };

			var descriptor = new BinaryDescriptor
			{
				Key = key,
				Value = value,
				UpdateType = UpdateType.NtpOnly,
				ArchType = ArchTypeE.x64,
			};

			Assert.Same(key, descriptor.Key);
			Assert.Same(value, descriptor.Value);
			Assert.Equal(UpdateType.NtpOnly, descriptor.UpdateType);
			Assert.Equal(ArchTypeE.x64, descriptor.ArchType);
		}

		[Fact]
		public void UpdateType_HasExpectedNumericValues()
		{
			Assert.Equal(0, (int)UpdateType.None);
			Assert.Equal(1, (int)UpdateType.NtpOnly);
			Assert.Equal(2, (int)UpdateType.References);
			Assert.Equal(3, (int)UpdateType.All);
		}

		[Fact]
		public void UpdateType_All_IsCombinationOfNtpAndReferences()
		{
			Assert.Equal(UpdateType.All, UpdateType.NtpOnly | UpdateType.References);
		}

		[Fact]
		public void ArchTypeE_HasExpectedNumericValues()
		{
			Assert.Equal(0, (int)ArchTypeE.Both);
			Assert.Equal(1, (int)ArchTypeE.x86);
			Assert.Equal(2, (int)ArchTypeE.x64);
		}

		[Fact]
		public void ReplaceItem_StoresAllProperties()
		{
			var imports = new Dictionary<string, string>();
			var delayImports = new Dictionary<string, string>();
			var binary = new Dictionary<string, BinaryDescriptor>();

			var item = new ReplaceItem
			{
				FileName = "chrome.exe",
				NullifyCertificateTable = true,
				Imports = imports,
				DelayImports = delayImports,
				Binary = binary,
			};

			Assert.Equal("chrome.exe", item.FileName);
			Assert.True(item.NullifyCertificateTable);
			Assert.Same(imports, item.Imports);
			Assert.Same(delayImports, item.DelayImports);
			Assert.Same(binary, item.Binary);
		}
	}
}
