namespace PerchPixies.Shell
{
    /// <summary>A character drawn from numbers instead of pictures.</summary>
    public interface ICodeDrawn
    {
        void Draw(Ink ink, double[] pose, Trail trail, double time);
        /// <summary>His two sides differ, such as one armoured arm and one hand for the axe. To face left he turns his head and feet; the picture is never mirrored, so nothing can change sides.</summary>
        bool Handed { get; }
        /// <summary>The picture will be mirrored after this. Never true for someone Handed.</summary>
        bool Flipped { get; set; }
        V FarPaw { get; } V NearPaw { get; }
    }
    /// <summary>The parts that follow late: degrees of extra swing for hair (root to tip) and cloth.</summary>
    public sealed class Trail { public double[] Hair = new double[5], HairV = new double[5], Cloth = new double[2], ClothV = new double[2]; }
}
