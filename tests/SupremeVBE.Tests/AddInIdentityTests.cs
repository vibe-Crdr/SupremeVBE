using System;
using System.Reflection;
using System.Runtime.InteropServices;
using SupremeVBE.Com;
using SupremeVBE.UI;
using Xunit;

namespace SupremeVBE.Tests
{
    public class AddInIdentityTests
    {
        [Fact]
        public void Connect_is_the_com_addin_entry_point()
        {
            Type type = typeof(Connect);
            Assert.True(type.IsPublic);
            Assert.True(type.IsSealed);
            ComVisibleAttribute visible = Require(type.GetCustomAttribute<ComVisibleAttribute>());
            Assert.True(visible.Value);
            ProgIdAttribute progId = Require(type.GetCustomAttribute<ProgIdAttribute>());
            Assert.Equal(AddInIds.ConnectProgId, progId.Value);
            Assert.Equal(AddInIds.ConnectClsid, type.GUID.ToString("D").ToUpperInvariant());
            Assert.Contains(typeof(IDTExtensibility2), type.GetInterfaces());
        }

        [Fact]
        public void Tool_window_host_is_a_distinct_com_control()
        {
            Type type = typeof(ToolWindowHost);
            ProgIdAttribute progId = Require(type.GetCustomAttribute<ProgIdAttribute>());
            Assert.Equal(AddInIds.ToolWindowProgId, progId.Value);
            Assert.Equal(AddInIds.ToolWindowClsid, type.GUID.ToString("D").ToUpperInvariant());
            Assert.NotEqual(AddInIds.ConnectClsid, AddInIds.ToolWindowClsid);
            Assert.NotEqual(AddInIds.ConnectClsid, AddInIds.ToolWindowPosition);
            Assert.NotEqual(AddInIds.ToolWindowClsid, AddInIds.ToolWindowPosition);
            Assert.True(Guid.TryParse(AddInIds.ToolWindowPosition, out Guid position));
            Assert.NotEqual(Guid.Empty, position);
        }

        [Fact]
        public void Registration_script_can_read_the_public_contract()
        {
            Type type = typeof(AddInIds);
            Assert.Equal("SupremeVBE.AddInIds", type.FullName);
            Assert.NotNull(type.GetField(nameof(AddInIds.FriendlyName)));
            Assert.NotNull(type.GetField(nameof(AddInIds.Description)));
            Assert.NotNull(type.GetField(nameof(AddInIds.ConnectProgId)));
            Assert.False(string.IsNullOrWhiteSpace(AddInIds.FriendlyName));
            Assert.Contains("VBE", AddInIds.Description);
        }

        private static T Require<T>(T? value) where T : class
        {
            Assert.NotNull(value);
            return value!;
        }
    }
}
