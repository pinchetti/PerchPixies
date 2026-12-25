namespace PerchPixies.Shell
{
    /// <summary>A character drawn from numbers instead of pictures.</summary>
    public interface ICodeDrawn { void Draw(Ink ink, double[] pose, Trail trail, double time); bool Flipped { get; set; } V FarPaw { get; } V NearPaw { get; } }
    /// <summary>The parts that follow late: degrees of extra swing for hair (root to tip) and cloth.</summary>
    public sealed class Trail { public double[] Hair = new double[5], HairV = new double[5], Cloth = new double[2], ClothV = new double[2]; }
}
