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
}
