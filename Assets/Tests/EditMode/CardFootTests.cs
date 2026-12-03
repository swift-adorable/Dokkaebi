using NUnit.Framework;
using UnityEngine;

/// <summary>결정 2-181 — 게임 각도로 지은 네모 소품 그림은 그림 안쪽 「땅 가운데」 픽셀이 놓는 자리에 와야 한다.</summary>
public class CardFootTests
{
    [TestCase("pyeongsang")]
    [TestCase("jangdokdae")]
    public void 땅_가운데_픽셀이_놓는_자리에_보인다(string sprite)
    {
        var tex = Resources.Load<Texture2D>($"World/{sprite}");
        Assert.IsNotNull(tex);
        float ppm = BuildingSprite.PixelsPerMeter;
        Vector3 off = ArtCatalog.CardFootOffset(sprite, ppm);
        Assert.AreEqual(0f, off.y, 1e-4f, "밑동이 땅 위에 있지 않다");
        Assert.Greater(off.magnitude, 0.1f, "발 자리 표가 비었다");
        // 카드 밑동 = 놓는 자리 + off. 그림 안 땅 가운데 픽셀이 화면에서 놓는 자리(원점)와 겹치는지 — 시선에 수직한 성분만 본다
        Quaternion t = ArtCatalog.CardTilt;
        Vector3 fwd = t * Vector3.forward;
        Vector3 pixelHeight = t * Vector3.up * (FootPx(sprite) / ppm);
        Vector3 seen = off + pixelHeight;
        Vector3 across = seen - fwd * Vector3.Dot(seen, fwd);
        Assert.Less(across.magnitude, 1e-3f, $"화면에서 {across.magnitude:0.000}m 어긋난다");
        Assert.Less(FootPx(sprite), tex.height, "땅 가운데 픽셀이 그림 밖이다");
    }

    [Test]
    public void 표에_없는_그림은_그대로다() => Assert.AreEqual(Vector3.zero, ArtCatalog.CardFootOffset("jars", BuildingSprite.PixelsPerMeter));

    private static float FootPx(string sprite) => sprite == "pyeongsang" ? 23.91f : 19.09f;
}
