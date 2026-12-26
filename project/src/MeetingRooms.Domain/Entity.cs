namespace MeetingRooms.Domain;

/// <summary>
/// エンティティの基底クラス。ID が同じなら同じもの、とみなす。
/// </summary>
/// <remarks>
/// - 値オブジェクト（record）は「中身が全部同じなら同じ」。エンティティは「ID が同じなら、状態が違っても同じ」。
/// - 型が違えば ID が同じでも等しくない（GetType() で比べる）。
/// - ID は生成後に変わらないので、GetHashCode を ID から計算しても HashSet や Dictionary で見失わない。
/// </remarks>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : notnull
{
    protected Entity(TId id)
    {
        Id = id;
    }

    /// <summary>同一性を表す ID。生成後は変わらない。</summary>
    public TId Id { get; }

    public bool Equals(Entity<TId>? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other.GetType() == GetType()
            && EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    // Equals と == の意味を揃える（片方だけ ID 比較だと読み手が混乱するため）。
    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !(left == right);
}
