namespace Fishing.Core
{
    /// <summary>
    /// Whether things cost money and fish bring some. Off for as long as the rewards, and the hours they take, are being worked out anew: then
    /// everything at the hut is free, nothing is paid for a fish, what is in the tin stays as it is, and no page names an amount.
    /// Tools/check turns it on, because its simulations are there to work that out.
    /// </summary>
    public static class Prices
    {
        public static bool On;
        /// <summary>The word that starts the game with prices and locks, for a trial beside the free one: Fishing -prices.</summary>
        public const string Word = "-prices";
        /// <summary>Looks for that word among those that the game was started with. Without it nothing changes.</summary>
        public static void Ask(string[] said) { if (System.Array.IndexOf(said, Word) >= 0) On = Locks.On = true; }
    }

    /// <summary>
    /// Whether the steps at the lodge open anything. Off for as long as everything is to be tried: then every shelf, the trail, the boats, the echo
    /// sounder, the order for a large fish and all the talk are there from the first minute. The standing itself is counted and shown as ever.
    /// </summary>
    public static class Locks { public static bool On; }
}
