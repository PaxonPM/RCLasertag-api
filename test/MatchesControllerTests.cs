using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;

namespace test
{
    public class MatchesControllerTests
    {
        private static MatchesController CreateController() =>
            new(new MatchesRepository(), new PlayersRepository());

        private static CreateMatchDto Dto(string inviter, string opponent) =>
            new() { InviterUsername = inviter, OpponentUsername = opponent };

        private static MatchDto CreateValid(MatchesController controller)
        {
            var result = controller.Create(Dto("frederik", "dustqueen"));
            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            return Assert.IsType<MatchDto>(created.Value);
        }

        [Fact]
        public void Create_BothExist_ReturnsCreated_InviterOnLeft()
        {
            var match = CreateValid(CreateController());

            Assert.Equal("frederik", match.Player1.Username);
            Assert.Equal("dustqueen", match.Player2.Username);
            Assert.Equal("Inferno X", match.Player1.TruckName);
            Assert.Equal(10, match.Player1.Hp);
            Assert.Equal(10, match.Player2.Hp);
            Assert.Equal("Waiting", match.Status);
        }

        [Fact]
        public void Create_UsesSpellingFromMockData()
        {
            var result = CreateController().Create(Dto(" FREDERIK ", "DustQueen"));

            var match = (MatchDto)((CreatedAtActionResult)result.Result!).Value!;
            Assert.Equal("frederik", match.Player1.Username);
            Assert.Equal("dustqueen", match.Player2.Username);
        }

        [Fact]
        public void Create_UnknownInviter_ReturnsNotFound()
        {
            var result = CreateController().Create(Dto("findesikke", "dustqueen"));

            var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
            Assert.Contains("findesikke", (string)notFound.Value!);
        }

        [Fact]
        public void Create_UnknownOpponent_ReturnsNotFound()
        {
            var result = CreateController().Create(Dto("frederik", "findesikke"));

            Assert.IsType<NotFoundObjectResult>(result.Result);
        }

        [Fact]
        public void Create_SamePlayer_ReturnsBadRequest()
        {
            var result = CreateController().Create(Dto("frederik", "Frederik"));

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public void Create_NewMatch_CancelsOldActiveMatch()
        {
            var controller = CreateController();
            var first = CreateValid(controller);
            CreateValid(controller);

            var old = (MatchDto)((OkObjectResult)controller.GetById(first.Id).Result!).Value!;
            Assert.Equal("Cancelled", old.Status);
        }

        [Fact]
        public void GetById_Unknown_ReturnsNotFound()
        {
            Assert.IsType<NotFoundResult>(CreateController().GetById(999).Result);
        }

        [Fact]
        public void ReportState_NoActiveMatch_ReturnsNotFound()
        {
            var result = CreateController().ReportState(new GameStateDto { Round = 1, Phase = "COUNTDOWN", Hp1 = 10, Hp2 = 10, MaxHp = 10 });

            Assert.IsType<NotFoundObjectResult>(result.Result);
        }

        [Fact]
        public void ReportState_UpdatesHpOnActiveMatch()
        {
            var controller = CreateController();
            var match = CreateValid(controller);

            controller.ReportState(new GameStateDto { Round = 1, Phase = "COUNTDOWN", Hp1 = 10, Hp2 = 10, MaxHp = 10 });
            controller.ReportState(new GameStateDto { Round = 1, Phase = "PLAYING", Hp1 = 9, Hp2 = 6, MaxHp = 10 });

            var updated = (MatchDto)((OkObjectResult)controller.GetById(match.Id).Result!).Value!;
            Assert.Equal("Playing", updated.Status);
            Assert.Equal(9, updated.Player1.Hp);
            Assert.Equal(6, updated.Player2.Hp);
        }

        [Fact]
        public void ReportState_Result_SetsWinnerUsername()
        {
            var controller = CreateController();
            var match = CreateValid(controller);

            controller.ReportState(new GameStateDto { Round = 1, Phase = "COUNTDOWN", Hp1 = 10, Hp2 = 10, MaxHp = 10 });
            controller.ReportState(new GameStateDto { Round = 1, Phase = "RESULT", Hp1 = 0, Hp2 = 4, Winner = 2, MaxHp = 10 });

            var finished = (MatchDto)((OkObjectResult)controller.GetById(match.Id).Result!).Value!;
            Assert.Equal("Finished", finished.Status);
            Assert.Equal("dustqueen", finished.Winner);
        }

        // ---------- Statistik efter kamp ----------

        private static (MatchesController controller, PlayersRepository players) CreateWithPlayers()
        {
            var players = new PlayersRepository();
            return (new MatchesController(new MatchesRepository(), players), players);
        }

        private static void PlayToResult(MatchesController controller, int hp1, int hp2, int? winner)
        {
            controller.ReportState(new GameStateDto { Round = 1, Phase = "COUNTDOWN", Hp1 = 10, Hp2 = 10, MaxHp = 10 });
            controller.ReportState(new GameStateDto { Round = 1, Phase = "PLAYING", Hp1 = hp1, Hp2 = hp2, MaxHp = 10 });
            controller.ReportState(new GameStateDto { Round = 1, Phase = "RESULT", Hp1 = hp1, Hp2 = hp2, Winner = winner, MaxHp = 10 });
        }

        [Fact]
        public void ReportState_Result_UpdatesWinsLossesAndHits()
        {
            var (controller, players) = CreateWithPlayers();
            CreateValid(controller); // frederik (14-6, 212 hits) mod dustqueen (8-9, 131 hits)

            PlayToResult(controller, hp1: 0, hp2: 4, winner: 2);

            var frederik = players.GetByUsername("frederik")!;
            var dustqueen = players.GetByUsername("dustqueen")!;
            Assert.Equal(14, frederik.Wins);
            Assert.Equal(7, frederik.Losses);
            Assert.Equal(212 + 6, frederik.HitsLanded);   // dustqueen mistede 6 HP
            Assert.Equal(9, dustqueen.Wins);
            Assert.Equal(9, dustqueen.Losses);
            Assert.Equal(131 + 10, dustqueen.HitsLanded); // frederik mistede alle 10 HP
        }

        [Fact]
        public void ReportState_ResultSentTwice_CountsOnlyOnce()
        {
            var (controller, players) = CreateWithPlayers();
            CreateValid(controller);

            PlayToResult(controller, hp1: 0, hp2: 4, winner: 2);
            controller.ReportState(new GameStateDto { Round = 1, Phase = "RESULT", Hp1 = 0, Hp2 = 4, Winner = 2, MaxHp = 10 });
            controller.ReportState(new GameStateDto { Round = 1, Phase = "REMATCH", Hp1 = 0, Hp2 = 4, Winner = 2, MaxHp = 10 });

            Assert.Equal(9, players.GetByUsername("dustqueen")!.Wins);
            Assert.Equal(7, players.GetByUsername("frederik")!.Losses);
        }

        [Fact]
        public void ReportState_PlayingOnly_DoesNotChangeStats()
        {
            var (controller, players) = CreateWithPlayers();
            CreateValid(controller);

            controller.ReportState(new GameStateDto { Round = 1, Phase = "COUNTDOWN", Hp1 = 10, Hp2 = 10, MaxHp = 10 });
            controller.ReportState(new GameStateDto { Round = 1, Phase = "PLAYING", Hp1 = 3, Hp2 = 5, MaxHp = 10 });

            var frederik = players.GetByUsername("frederik")!;
            Assert.Equal(14, frederik.Wins);
            Assert.Equal(6, frederik.Losses);
            Assert.Equal(212, frederik.HitsLanded);
        }

        [Fact]
        public void ReportState_ResultWithoutWinner_DoesNotChangeStats()
        {
            var (controller, players) = CreateWithPlayers();
            CreateValid(controller);

            PlayToResult(controller, hp1: 5, hp2: 5, winner: null);

            Assert.Equal(6, players.GetByUsername("frederik")!.Losses);
            Assert.Equal(9, players.GetByUsername("dustqueen")!.Losses);
        }
    }
}
