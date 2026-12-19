namespace PSW.AI
{
    public readonly struct BotWeights
    {
        public BotWeights(double damage, double sink, double risk, double loss,
            double approach, double blocking, double repeat, double swap, double outcome = 0, DuelWeights duel = default)
        {
            Damage = damage;
            Sink = sink;
            Risk = risk;
            Loss = loss;
            Approach = approach;
            Blocking = blocking;
            Repeat = repeat;
            Swap = swap;
            Outcome = outcome;
            Duel = duel;
        }

        public double Damage { get; }
        public double Sink { get; }
        public double Risk { get; }
        public double Loss { get; }
        public double Approach { get; }
        public double Blocking { get; }
        public double Repeat { get; }
        public double Swap { get; }
        public double Outcome { get; }
        public DuelWeights Duel { get; }
    }
}
