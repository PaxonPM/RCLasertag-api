using RCLasertag_api.Services;

namespace test
{
    public class SessionStoreTests
    {
        private class FakeTime : TimeProvider
        {
            public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
            public override DateTimeOffset GetUtcNow() => Now;
        }

        [Fact]
        public void GetUsername_LoginExpiresAfterLifetime()
        {
            var time = new FakeTime();
            var store = new SessionStore(time);
            var token = store.Create("frederik");

            time.Now += SessionStore.Lifetime - TimeSpan.FromMinutes(1);
            Assert.Equal("frederik", store.GetUsername(token));

            time.Now += TimeSpan.FromMinutes(1);
            Assert.Null(store.GetUsername(token));
        }

        [Fact]
        public void RemoveUser_ExceptToken_KeepsThatLogin()
        {
            var store = new SessionStore(TimeProvider.System);
            var current = store.Create("frederik");
            var other = store.Create("frederik");

            store.RemoveUser("frederik", exceptToken: current);

            Assert.Equal("frederik", store.GetUsername(current));
            Assert.Null(store.GetUsername(other));
        }

        [Fact]
        public void Create_ReturnsUniqueTokens()
        {
            var store = new SessionStore(TimeProvider.System);

            var first = store.Create("frederik");
            var second = store.Create("frederik");

            Assert.NotEqual(first, second);
            Assert.Equal("frederik", store.GetUsername(first));
            Assert.Equal("frederik", store.GetUsername(second));
        }

        [Fact]
        public void GetUsername_UnknownToken_ReturnsNull()
        {
            Assert.Null(new SessionStore(TimeProvider.System).GetUsername("ukendt"));
        }

        [Fact]
        public void RemoveUser_InvalidatesAllTokensOfThatUserOnly()
        {
            var store = new SessionStore(TimeProvider.System);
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
            var store = new SessionStore(TimeProvider.System);
            var token = store.Create("frederik");

            store.RemoveUser("findesikke");

            Assert.Equal("frederik", store.GetUsername(token));
        }

        [Fact]
        public void Remove_MakesTokenInvalid()
        {
            var store = new SessionStore(TimeProvider.System);
            var token = store.Create("frederik");

            store.Remove(token);

            Assert.Null(store.GetUsername(token));
        }
    }
}
