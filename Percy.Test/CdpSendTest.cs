using Xunit;
using Moq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace PercyIO.Playwright.Tests
{
    // CdpSend binds ICDPSession.SendAsync at runtime so the SDK works on Playwright
    // before and after 1.65, which added an optional third parameter (PER-11924).
    public class CdpSendTest
    {
        private static JsonElement? CdpSend(ICDPSession session, string method, Dictionary<string, object>? args)
        {
            var cdpSend = typeof(Percy).GetMethod("CdpSend", BindingFlags.NonPublic | BindingFlags.Static)!;
            try
            {
                return (JsonElement?)cdpSend.Invoke(null, new object?[] { session, method, args });
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                throw e.InnerException;
            }
        }

        [Fact]
        public void PassesMethodAndArgsAndReturnsResult()
        {
            var args = new Dictionary<string, object> { { "depth", -1 } };
            var result = JsonDocument.Parse("{\"root\":{}}").RootElement;
            var session = new Mock<ICDPSession>();
            session.Setup(s => s.SendAsync("DOM.getDocument", args)).ReturnsAsync(result);

            var actual = CdpSend(session.Object, "DOM.getDocument", args);

            Assert.True(actual.HasValue);
            Assert.True(actual!.Value.TryGetProperty("root", out _));
            session.Verify(s => s.SendAsync("DOM.getDocument", args), Times.Once);
        }

        [Fact]
        public void RethrowsTheUnderlyingError()
        {
            var session = new Mock<ICDPSession>();
            session.Setup(s => s.SendAsync("DOM.enable", null))
                .ReturnsAsync(() => throw new PlaywrightException("Target closed"));

            var err = Assert.Throws<PlaywrightException>(() => CdpSend(session.Object, "DOM.enable", null));
            Assert.Equal("Target closed", err.Message);
        }
    }
}
