using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Prosjekt.Services;

namespace Prosjekt.Xunit.Test.ServiceTest
{
    public class SecurityHeadersTest
    {
        private static async Task<HttpContext> KjorPipeline()
        {
            var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            app.UseSecurityHeaders();
            var context = new DefaultHttpContext();

            await app.Build()(context);

            return context;
        }

        private static string GetScriptSrc(string policy) =>
            policy.Split(';').Select(d => d.Trim()).Single(d => d.StartsWith("script-src"));

        [Theory]
        [InlineData("X-Content-Type-Options", "nosniff")]
        [InlineData("X-Frame-Options", "DENY")]
        [InlineData("X-XSS-Protection", "1; mode=block")]
        [InlineData("Referrer-Policy", "strict-origin-when-cross-origin")]
        public async Task UseSecurityHeaders_SetsHeader(string headerName, string expectedValue)
        {
            var context = await KjorPipeline();

            Assert.Equal(expectedValue, context.Response.Headers[headerName].ToString());
        }

        [Fact]
        public async Task UseSecurityHeaders_SetsPolicyWithSameNonceAsViews()
        {
            var context = await KjorPipeline();

            var nonce = context.CspNonce();
            Assert.False(string.IsNullOrEmpty(nonce));
            Assert.Equal(SecurityHeaders.ContentSecurityPolicy(nonce), context.Response.Headers.ContentSecurityPolicy.ToString());
        }

        [Fact]
        public async Task UseSecurityHeaders_GivesNewNonceForEachRequest()
        {
            var forste = await KjorPipeline();
            var andre = await KjorPipeline();

            Assert.NotEqual(forste.CspNonce(), andre.CspNonce());
        }

        [Fact]
        public void ContentSecurityPolicy_ScriptSrcUsesNonceInsteadOfUnsafeInline()
        {
            var scriptSrc = GetScriptSrc(SecurityHeaders.ContentSecurityPolicy("abc123"));

            Assert.Contains("'nonce-abc123'", scriptSrc);
            Assert.DoesNotContain("'unsafe-inline'", scriptSrc);
        }

        [Theory]
        [InlineData("default-src 'self'")]
        [InlineData("object-src 'none'")]
        [InlineData("frame-ancestors 'none'")]
        [InlineData("base-uri 'self'")]
        [InlineData("form-action 'self'")]
        public void ContentSecurityPolicy_ContainsDirective(string directive)
        {
            Assert.Contains(directive, SecurityHeaders.ContentSecurityPolicy("abc123"));
        }
    }
}
