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
        public void RemoveUser_InvalidatesAllTokensOfThatUserOnly()
        {
            var store = new SessionStore();
            var first = store.Create("frederik");
            var second = store.Create("FREDERIK");
            var other = store.Create("dustqueen");

            store.RemoveUser("frederik");

            Assert.Null(store.GetUsername(first));
            Assert.Null(store.GetUsername(second));
            Assert.Equal("dustqueen", store.GetUsername(other));
        }

        [Fact]
        public void RemoveUser_UnknownUser_DoesNothing()
        {
            var store = new SessionStore();
            var token = store.Create("frederik");

            store.RemoveUser("findesikke");

            Assert.Equal("frederik", store.GetUsername(token));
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
