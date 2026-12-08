using RCLasertag_api.Services;

namespace test
{
    public class SessionStoreTests
    {
        [Fact]
        public void Create_ReturnsUniqueTokens()
        {
            var store = new SessionStore();

            var first = store.Create("frederik");
            var second = store.Create("frederik");

            Assert.NotEqual(first, second);
            Assert.Equal("frederik", store.GetUsername(first));
            Assert.Equal("frederik", store.GetUsername(second));
        }

        [Fact]
        public void GetUsername_UnknownToken_ReturnsNull()
        {
            Assert.Null(new SessionStore().GetUsername("ukendt"));
        }

        [Fact]
        public void Remove_MakesTokenInvalid()
        {
            var store = new SessionStore();
            var token = store.Create("frederik");

            store.Remove(token);

            Assert.Null(store.GetUsername(token));
        }
    }
}
