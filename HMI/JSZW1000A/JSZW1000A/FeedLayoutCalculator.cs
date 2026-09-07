namespace JSZW1000A
{
    internal sealed class FeedLayoutCalculator
    {
        private readonly FeedSpecConfig config;
        private readonly FeedTPointSet tPoints;

        public FeedLayoutCalculator(FeedSpecConfig config)
        {
            this.config = config;
            tPoints = config.TPoints ?? throw new InvalidOperationException(MissingTPointMessage);
        }

        public static int CalculateSuctionGroups(int width, int maxSuctionGroups)
        {
            if (width <= 0 || width > FeedSpecConfig.MaxWidth)
                throw new ArgumentOutOfRangeException(nameof(width));

            return Math.Min((int)Math.Ceiling(width / 200.0), maxSuctionGroups);
        }

        public FeedReleasePositions CalculateReleasePositions(int length, int plateCount)
        {
            if (length < FeedSpecConfig.MinLength || length > config.MaxLength)
            {
                throw new ArgumentException(
                    Strings.Format(
                        "Feed.Error.PlateLengthRange60010000",
                        FormatFeedLength(FeedSpecConfig.MinLength),
                        FormatFeedLength(config.MaxLength)));
            }

            if (plateCount < 1 || plateCount > 4)
                throw new ArgumentException(Strings.Get("Feed.Error.PlateCountRange1To4"));

            return CalculateConfiguredLayout(length, plateCount);
        }

        private static string MissingTPointMessage =>
            Strings.Get(
                "Feed.Error.FeedSpecMissingTPoints",
                "当前规格后夹送参数未配置，无法计算自动送料位置。");

        private static string FormatFeedLength(double mm)
        {
            return MainFrm.FormatDisplayLengthWithUnit(mm);
        }

        private FeedReleasePositions CalculateConfiguredLayout(int length, int plateCount)
        {
            foreach (var layout in GetCandidateLayouts(length, plateCount))
            {
                double[]? positions = TryCalculateLayout(length, layout);
                if (positions != null)
                    return ToReleasePositions(positions);
            }

            throw new InvalidOperationException(GetNoLayoutMessage(plateCount));
        }

        private IEnumerable<FeedAnchor[]> GetCandidateLayouts(int length, int plateCount)
        {
            if (config.SpecCode == 400)
            {
                foreach (var layout in GetFourMeterCandidateLayouts(plateCount))
                    yield return layout;
                yield break;
            }

            foreach (var layout in GetTenMeterCandidateLayouts(length, plateCount))
                yield return layout;
        }

        private IEnumerable<FeedAnchor[]> GetFourMeterCandidateLayouts(int plateCount)
        {
            var p12 = FeedAnchor.Pair(tPoints.T1, tPoints.T2);
            var p23 = FeedAnchor.Pair(tPoints.T2, tPoints.T3);
            var p34 = FeedAnchor.Pair(tPoints.T3, tPoints.T4);

            switch (plateCount)
            {
                case 1:
                    yield return new[] { p12 };
                    yield return new[] { p23 };
                    yield return new[] { p34 };
                    break;
                case 2:
                    yield return new[] { p12, p34 };
                    break;
                case 3:
                    yield return new[] { p12, p23, p34 };
                    break;
            }
        }

        private IEnumerable<FeedAnchor[]> GetTenMeterCandidateLayouts(int length, int plateCount)
        {
            var p12 = FeedAnchor.Pair(tPoints.T1, tPoints.T2);
            var p23 = FeedAnchor.Pair(tPoints.T2, tPoints.T3);
            var p34 = FeedAnchor.Pair(tPoints.T3, tPoints.T4);

            switch (plateCount)
            {
                case 1:
                    if (length >= 5000)
                        yield return new[] { FeedAnchor.MachineCenter() };

                    yield return new[] { p34 };
                    if (tPoints.HasExtendedPairs)
                    {
                        yield return new[] { FeedAnchor.Pair(tPoints.T5!.Value, tPoints.T6!.Value) };
                    }
                    break;
                case 2:
                    yield return new[] { p12, p34 };
                    if (tPoints.HasExtendedPairs)
                    {
                        var p56 = FeedAnchor.Pair(tPoints.T5!.Value, tPoints.T6!.Value);
                        yield return new[] { p23, p56 };
                        if (tPoints.T8.HasValue)
                            yield return new[] { p56, FeedAnchor.Pair(tPoints.T7!.Value, tPoints.T8.Value) };
                    }
                    break;
                case 3:
                    if (tPoints.HasExtendedPairs && tPoints.HasDenseTriples)
                    {
                        yield return new[] { p12, p34, FeedAnchor.Pair(tPoints.T8!.Value, tPoints.T8B!.Value) };
                        yield return new[] { p23, FeedAnchor.Pair(tPoints.T5!.Value, tPoints.T6!.Value), FeedAnchor.Pair(tPoints.T9!.Value, tPoints.T9B!.Value) };
                    }
                    break;
                case 4:
                    if (tPoints.HasDenseTriples)
                    {
                        yield return new[] { p12, p34, FeedAnchor.Pair(tPoints.T8!.Value, tPoints.T8B!.Value), FeedAnchor.Pair(tPoints.T9!.Value, tPoints.T9B!.Value) };
                    }
                    break;
            }
        }

        private double[]? TryCalculateLayout(int length, FeedAnchor[] layout)
        {
            double[] positions = new double[layout.Length];

            for (int i = 0; i < layout.Length; i++)
            {
                var position = CalculateAnchorPosition(length, layout[i]);
                if (!position.IsValid)
                    return null;

                if (i > 0 && position.Value - (positions[i - 1] + length) < 50)
                    return null;

                positions[i] = position.Value;
            }

            return positions;
        }

        private (bool IsValid, double Value) CalculateAnchorPosition(int length, FeedAnchor anchor)
        {
            if (!anchor.IsMachineCenter)
                return CalculatePosition(length, anchor.TRight, anchor.TLeft);

            double headPos = (config.MaxLength + length) / 2.0;
            double tailPos = headPos - length;
            if (tailPos < 0 || headPos > config.MaxLength)
                return (false, 0);

            return (true, headPos);
        }

        private FeedReleasePositions ToReleasePositions(double[] positions)
        {
            return new FeedReleasePositions(
                positions.Length > 0 ? positions[0] : 0,
                positions.Length > 1 ? positions[1] : 0,
                positions.Length > 2 ? positions[2] : 0,
                positions.Length > 3 ? positions[3] : 0);
        }

        private static string GetNoLayoutMessage(int plateCount)
        {
            return plateCount switch
            {
                1 => Strings.Get("Feed.Error.InvalidFeedPosition"),
                2 => Strings.Get("Feed.Error.NoTwoGroupPosition"),
                3 => Strings.Get("Feed.Error.NoThreeGroupPosition"),
                4 => Strings.Get("Feed.Error.FourGroupSpacingInsufficient"),
                _ => Strings.Get("Feed.Error.InvalidGroupCount")
            };
        }

        private (bool IsValid, double Value) CalculatePosition(int length, double tRight, double tLeft)
        {
            double minH = tLeft + 10;
            double maxH = tRight - 10 + length;

            if (minH > maxH)
                return (false, 0);

            double groupCenter = (tLeft + tRight) / 2;
            double headPos = groupCenter + length / 2.0;

            if (headPos < minH || headPos > maxH)
                headPos = Math.Clamp(headPos, minH, maxH);

            double tailPos = headPos - length;
            if (headPos < tLeft + 10 || tailPos > tRight - 10 || tailPos < 0 || headPos > config.MaxLength)
                return (false, 0);

            return (true, headPos);
        }

        private readonly struct FeedAnchor
        {
            private FeedAnchor(double tRight, double tLeft, bool isMachineCenter)
            {
                TRight = tRight;
                TLeft = tLeft;
                IsMachineCenter = isMachineCenter;
            }

            public double TRight { get; }
            public double TLeft { get; }
            public bool IsMachineCenter { get; }

            public static FeedAnchor Pair(double tRight, double tLeft)
            {
                return new FeedAnchor(tRight, tLeft, false);
            }

            public static FeedAnchor MachineCenter()
            {
                return new FeedAnchor(0, 0, true);
            }
        }
    }

    internal readonly struct FeedReleasePositions
    {
        public FeedReleasePositions(double releasePos1, double releasePos2, double releasePos3, double releasePos4)
        {
            ReleasePos1 = releasePos1;
            ReleasePos2 = releasePos2;
            ReleasePos3 = releasePos3;
            ReleasePos4 = releasePos4;
        }

        public double ReleasePos1 { get; }
        public double ReleasePos2 { get; }
        public double ReleasePos3 { get; }
        public double ReleasePos4 { get; }
    }
}
