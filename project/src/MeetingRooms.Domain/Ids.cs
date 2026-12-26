namespace MeetingRooms.Domain;

// 強く型付けした ID。Guid をそのまま使うと、RoomId を渡すべき引数に ReservationId を渡しても
// コンパイラが気づけない。型を分けておけば、取り違えはコンパイルエラーになる。
//
// - readonly record struct：小さく、値で比べたいので record struct にした（読み物002の7章）。
// - Guid.Empty は「未設定」の取り違えを防ぐため、コンストラクターで拒否する。
//   ただし struct なので default(RoomId) だけは防げない（Value が Guid.Empty になる）。
// - New() は Guid.CreateVersion7()：時刻順に並ぶ Guid なので、段階3で DB の主キーにしたときに索引が断片化しにくい。

/// <summary>会議室の ID。</summary>
public readonly record struct RoomId
{
    public RoomId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("RoomId に空の Guid（Guid.Empty）は使えません。", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    /// <summary>新しい ID を払い出す。</summary>
    public static RoomId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>予約の ID。</summary>
public readonly record struct ReservationId
{
    public ReservationId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("ReservationId に空の Guid（Guid.Empty）は使えません。", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    /// <summary>新しい ID を払い出す。</summary>
    public static ReservationId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
