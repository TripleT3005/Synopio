using Synopio.Engine.Comparison;

namespace Synopio.Engine.Tests;

public class SequenceMatcherTests
{
    // Helpers
    private static (int[] Left, int[] Right) WithEdits(int length, int edits, int seed)
    {
        var random = new Random(seed);
        var left = Enumerable.Range(0, length).Select(_ => random.Next(4)).ToArray();
        var right = left.ToList();
        for (var edit = 0; edit < edits; edit++)
        {
            var position = random.Next(right.Count);
            switch (edit % 3)
            {
                case 0:
                    right[position] = 4;
                    break;
                case 1:
                    right.Insert(position, 4);
                    break;
                default:
                    right.RemoveAt(position);
                    break;
            }
        }

        return (left, [.. right]);
    }

    // Each level has one anchor that is unique only inside the gap of the level above: m_k is followed by a
    // copy of m_(k-1), which makes m_(k-1) ambiguous on all outer levels.
    private static (int[] Left, int[] Right) NestedAnchors(int levels)
    {
        int[] Side(int openOffset, int closeOffset)
        {
            var words = new List<int>();
            for (var level = levels; level >= 1; level--)
            {
                words.Add(openOffset + level);
            }

            for (var level = 1; level <= levels; level++)
            {
                words.Add(level);
                if (level > 1)
                {
                    words.Add(level - 1);
                }

                words.Add(closeOffset + level);
            }

            return [.. words];
        }

        return (Side(levels, 2 * levels), Side(3 * levels, 4 * levels));
    }

    // Tests
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void LargeRegionWithoutUniqueElementsIsMatched(int seed)
    {
        const int Edits = 30;
        var (left, right) = WithEdits(5_000, Edits, seed);

        var (leftMatched, rightMatched) = SequenceMatcher.Match(left, right);

        Assert.Equal(leftMatched.Count(matched => matched), rightMatched.Count(matched => matched));
        Assert.True(leftMatched.Count(matched => !matched) <= 2 * Edits, $"{leftMatched.Count(matched => !matched)} unmatched");
    }

    [Fact]
    public void LargeRegionWithTooManyDifferencesStaysUnmatched()
    {
        var random = new Random(4);
        var left = Enumerable.Range(0, 5_000).Select(_ => random.Next(2)).ToArray();
        var right = Enumerable.Range(0, 5_000).Select(_ => 2 + random.Next(2)).ToArray();

        var (leftMatched, rightMatched) = SequenceMatcher.Match(left, right);

        Assert.DoesNotContain(true, leftMatched);
        Assert.DoesNotContain(true, rightMatched);
    }

    [Fact]
    public void DeeplyNestedAnchorsDoNotOverflowTheStack()
    {
        const int SmallStack = 256 * 1024;
        var (left, right) = NestedAnchors(2_000);
        (bool[] Left, bool[] Right)? result = null;
        Exception? failure = null;

        var thread = new Thread(
            () =>
            {
                try
                {
                    result = SequenceMatcher.Match(left, right);
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            },
            SmallStack);
        thread.Start();
        thread.Join();

        Assert.Null(failure);
        Assert.NotNull(result);
        var (leftMatched, rightMatched) = result.Value;
        Assert.Equal(leftMatched.Count(matched => matched), rightMatched.Count(matched => matched));
    }
}
