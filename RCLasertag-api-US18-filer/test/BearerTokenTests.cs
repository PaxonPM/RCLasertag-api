using RCLasertag_api.Services;

namespace test
{
    public class BearerTokenTests
    {
        [Theory]
        [InlineData("Bearer abc123", "abc123")]
        [InlineData("bearer abc123", "abc123")]
        [InlineData("Bearer   abc123  ", "abc123")]
        public void Parse_ValidHeader_ReturnsToken(string header, string expected)
        {
            Assert.Equal(expected, BearerToken.Parse(header));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("abc123")]
        [InlineData("Basic abc123")]
        [InlineData("Bearer ")]
        public void Parse_MissingOrInvalidHeader_ReturnsNull(string? header)
        {
            Assert.Null(BearerToken.Parse(header));
        }
    }
}
