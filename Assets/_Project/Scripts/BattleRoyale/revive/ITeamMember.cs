namespace Awlamy.BattleRoyale.Downed
{
    /// <summary>
    /// Implement on the player to tell the revive system which team it belongs to.
    /// Wire it to Mirror's NetworkTeam once the team layer lands (Mirror's NetworkTeam.teamId is a string).
    /// Kept as an interface so this module does not guess at a netcode API it cannot compile against.
    /// </summary>
    public interface ITeamMember
    {
        string TeamId { get; }
    }
}
