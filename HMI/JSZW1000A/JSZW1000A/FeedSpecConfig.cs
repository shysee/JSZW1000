namespace JSZW1000A
{
    internal sealed class FeedSpecConfig
    {
        public const int MinLength = 600;
        public const int MinWidth = 0;
        public const int MaxWidth = 1250;

        private FeedSpecConfig(int specCode, int maxLength, int maxSuctionGroups, FeedTPointSet? tPoints)
        {
            SpecCode = specCode;
            MaxLength = maxLength;
            MaxSuctionGroups = maxSuctionGroups;
            TPoints = tPoints;
        }

        public int SpecCode { get; }
        public int MaxLength { get; }
        public int MaxSuctionGroups { get; }
        public FeedTPointSet? TPoints { get; }
        public bool HasTPoints => TPoints != null;

        public static bool IsWidthWithinRange(double width)
        {
            return width >= MinWidth && width <= MaxWidth;
        }

        public static FeedSpecConfig FromConfiguredMachine(float configuredSpec)
        {
            int specCode = Convert.ToInt32(Math.Round(configuredSpec, MidpointRounding.AwayFromZero));

            if (specCode <= 400)
                return FourMeter;
            if (specCode <= 640)
                return SixPointFourMeter;
            if (specCode <= 800)
                return EightMeter;

            return TenMeter;
        }

        private static readonly FeedSpecConfig FourMeter = new(
            specCode: 400,
            maxLength: 4000,
            maxSuctionGroups: 2,
            tPoints: FeedTPointSet.FourMeter(909, 1614, 2409, 3114));

        private static readonly FeedSpecConfig SixPointFourMeter = new(
            specCode: 640,
            maxLength: 6400,
            maxSuctionGroups: 3,
            tPoints: null);

        private static readonly FeedSpecConfig EightMeter = new(
            specCode: 800,
            maxLength: 8000,
            maxSuctionGroups: 3,
            tPoints: null);

        private static readonly FeedSpecConfig TenMeter = new(
            specCode: 1000,
            maxLength: 10000,
            maxSuctionGroups: 3,
            tPoints: FeedTPointSet.TenMeter(
                783.5,
                1303.5,
                2098.5,
                2618.5,
                3685,
                5000,
                6315,
                7358.5,
                7878.5,
                8673.5,
                9193.5));
    }

    internal sealed class FeedTPointSet
    {
        private FeedTPointSet(
            double t1,
            double t2,
            double t3,
            double t4,
            double? t5,
            double? t6,
            double? t7,
            double? t8,
            double? t8B,
            double? t9,
            double? t9B)
        {
            T1 = t1;
            T2 = t2;
            T3 = t3;
            T4 = t4;
            T5 = t5;
            T6 = t6;
            T7 = t7;
            T8 = t8;
            T8B = t8B;
            T9 = t9;
            T9B = t9B;
        }

        public double T1 { get; }
        public double T2 { get; }
        public double T3 { get; }
        public double T4 { get; }
        public double? T5 { get; }
        public double? T6 { get; }
        public double? T7 { get; }
        public double? T8 { get; }
        public double? T8B { get; }
        public double? T9 { get; }
        public double? T9B { get; }

        public bool HasExtendedPairs => T5.HasValue && T6.HasValue && T7.HasValue;
        public bool HasDenseTriples => T8.HasValue && T8B.HasValue && T9.HasValue && T9B.HasValue;

        public static FeedTPointSet FourMeter(double t1, double t2, double t3, double t4)
        {
            return new FeedTPointSet(t1, t2, t3, t4, null, null, null, null, null, null, null);
        }

        public static FeedTPointSet TenMeter(
            double t1,
            double t2,
            double t3,
            double t4,
            double t5,
            double t6,
            double t7,
            double t8,
            double t8B,
            double t9,
            double t9B)
        {
            return new FeedTPointSet(t1, t2, t3, t4, t5, t6, t7, t8, t8B, t9, t9B);
        }
    }
}
