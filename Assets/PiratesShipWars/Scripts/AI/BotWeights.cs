namespace PSW.AI
{
    public readonly struct BotWeights
    {
        public BotWeights(double damage, double sink, double risk, double loss,
            double approach, double blocking, double repeat, double swap)
        {
            Damage = damage;
            Sink = sink;
            Risk = risk;
            Loss = loss;
            Approach = approach;
            Blocking = blocking;
            Repeat = repeat;
            Swap = swap;
        }

        public double Damage { get; }
        public double Sink { get; }
        public double Risk { get; }
        public double Loss { get; }
        public double Approach { get; }
        public double Blocking { get; }
        public double Repeat { get; }
        public double Swap { get; }
    }
}
