namespace DirectoryService.Domain.ValueObject;

// Ранг должности внутри подразделения.
// 1 — самый престижный (директор), далее по убыванию значимости.
// Уникален среди должностей одного подразделения,
// поэтому два разных подразделения могут иметь одинаковые ранги
public sealed record PositionRank : IComparable<PositionRank>
{
    public const int MinValue = 1;
    public const int MaxValue = 999;

    public int Value { get; }

    private PositionRank(int value)
    {
        Value = value;
    }

    public static PositionRank Create(int value)
    {
        if (value < MinValue)
        {
            throw new ArgumentException($"Ранг должности не может быть меньше {MinValue}", nameof(value));
        }

        if (value > MaxValue)
        {
            throw new ArgumentException($"Ранг должности не может быть больше {MaxValue}", nameof(value));
        }

        return new PositionRank(value);
    }

    // Меньшее число означает более высокий (престижный) ранг
    public int CompareTo(PositionRank? other)
    {
        if (other is null)
        {
            return 1;
        }

        return Value.CompareTo(other.Value);
    }

    public override string ToString() => Value.ToString();
}
