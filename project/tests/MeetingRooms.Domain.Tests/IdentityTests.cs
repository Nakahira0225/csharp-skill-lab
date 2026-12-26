using MeetingRooms.Domain;
using static MeetingRooms.Domain.Tests.TestData;

namespace MeetingRooms.Domain.Tests;

/// <summary>ID とエンティティの同一性に関するテスト。</summary>
public class IdentityTests
{
    // ---- 強く型付けした ID ----

    [Fact]
    public void 同じGuidから作ったIDは等しい()
    {
        var guid = Guid.NewGuid();

        Assert.Equal(new RoomId(guid), new RoomId(guid));
    }

    [Fact]
    public void 空のGuidではIDを作れない()
    {
        Assert.Throws<ArgumentException>(() => new RoomId(Guid.Empty));
        Assert.Throws<ArgumentException>(() => new ReservationId(Guid.Empty));
    }

    [Fact]
    public void Newで払い出したIDは毎回異なる()
    {
        Assert.NotEqual(RoomId.New(), RoomId.New());
    }


    // ---- エンティティの同一性 ----

    [Fact]
    public void IDが同じなら名前や定員が違っても同じ部屋()
    {
        var a = new Room(RoomIdOf(1), "会議室A", 6);
        var b = new Room(RoomIdOf(1), "会議室A（改装後）", 10);

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void IDが違えば名前と定員が同じでも別の部屋()
    {
        var a = new Room(RoomIdOf(1), "会議室A", 6);
        var b = new Room(RoomIdOf(2), "会議室A", 6);

        Assert.NotEqual(a, b);
        Assert.True(a != b);
    }

    [Fact]
    public void 状態を変えてもHashSetから見失わない()
    {
        var room = new Room(RoomIdOf(1), "会議室A", 6);
        HashSet<Room> rooms = [room];

        room.Rename("大会議室");
        room.ChangeCapacity(20);

        // record（値の等価性）だと、ここでハッシュ値が変わって見つからなくなる
        Assert.Contains(room, rooms);
    }

    [Fact]
    public void nullとは等しくない()
    {
        var room = new Room(RoomIdOf(1), "会議室A", 6);

        Room? none = null;

        Assert.False(room.Equals(none));
        Assert.False(room == none);
        Assert.True(room != none);
    }
}
