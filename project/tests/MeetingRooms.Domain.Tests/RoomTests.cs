using MeetingRooms.Domain;
using static MeetingRooms.Domain.Tests.TestData;

namespace MeetingRooms.Domain.Tests;

public class RoomTests
{
    // ---- 生成 ----

    [Fact]
    public void 名前の前後の空白は取り除かれる()
    {
        var room = new Room(RoomIdOf(1), "  会議室A ", 6);

        Assert.Equal("会議室A", room.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void 名前が空なら作れない(string name)
    {
        Assert.Throws<ArgumentException>(() => new Room(RoomIdOf(1), name, 6));
    }

    [Fact]
    public void 名前がnullなら作れない()
    {
        Assert.Throws<ArgumentNullException>(() => new Room(RoomIdOf(1), null!, 6));
    }

    [Fact]
    public void 名前は30文字ちょうどまで使える()
    {
        var room = new Room(RoomIdOf(1), new string('あ', 30), 6);

        Assert.Equal(30, room.Name.Length);
    }

    [Fact]
    public void 名前が31文字なら作れない()
    {
        Assert.Throws<ArgumentException>(() => new Room(RoomIdOf(1), new string('あ', 31), 6));
    }

    [Theory]
    [InlineData(1)] // 境界値：1人部屋（電話ブースなど）
    [InlineData(100)]
    public void 定員が1人以上なら作れる(int capacity)
    {
        Assert.Equal(capacity, new Room(RoomIdOf(1), "会議室A", capacity).Capacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void 定員が0人以下なら作れない(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Room(RoomIdOf(1), "会議室A", capacity));
    }

    // ---- 変更 ----

    [Fact]
    public void 名前を変えてもIDは変わらない()
    {
        var room = new Room(RoomIdOf(1), "会議室A", 6);

        room.Rename(" 大会議室 ");

        Assert.Equal("大会議室", room.Name);
        Assert.Equal(RoomIdOf(1), room.Id);
    }

    [Fact]
    public void 不正な名前への変更は拒否され元の名前のまま()
    {
        var room = new Room(RoomIdOf(1), "会議室A", 6);

        Assert.Throws<ArgumentException>(() => room.Rename(" "));
        Assert.Equal("会議室A", room.Name);
    }

    [Fact]
    public void 定員を0人に変えることはできない()
    {
        var room = new Room(RoomIdOf(1), "会議室A", 6);

        Assert.Throws<ArgumentOutOfRangeException>(() => room.ChangeCapacity(0));
        Assert.Equal(6, room.Capacity);
    }
}
