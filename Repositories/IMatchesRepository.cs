using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IMatchesRepository
    {
        Match? GetById(int id);

        /// <summary>Den nyeste kamp der ikke er færdig eller annulleret.</summary>
        Match? GetActive();

        /// <summary>Gemmer kampen og annullerer alle andre aktive kampe.</summary>
        Match Add(Match match);

        /// <summary>Kører en ændring på den aktive kamp. Returnerer null hvis der ingen aktiv kamp er.</summary>
        Match? UpdateActive(Func<Match, bool> change, out bool changed);

        /// <summary>Kampe gemmer brugernavne, så de skal opdateres når en spiller skifter navn.</summary>
        void RenamePlayer(string oldUsername, string newUsername);
    }
}
