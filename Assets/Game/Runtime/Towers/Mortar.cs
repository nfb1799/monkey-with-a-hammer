namespace MonkeyHammer
{
    /// <summary>Lobs a shell at where the monkey is standing. The marker shows for the whole flight.</summary>
    public sealed class Mortar : Tower
    {
        protected override void Fire() => Level.Projectiles.FireShell(this, Attack, muzzle.position, Flat.Of(Target));
    }
}
