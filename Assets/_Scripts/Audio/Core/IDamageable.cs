namespace AudioSystem
{
    /// <summary>
    /// Interfaz desacoplada para cualquier entidad capaz de recibir daño.
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(int amount);
    }
}
