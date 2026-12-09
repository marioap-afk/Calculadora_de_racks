namespace RackCad.Domain.Systems.Dynamic
{
    /// <summary>
    /// The depth recipe of a structure, and with it the system it belongs to. Both recipes are the same except at two pallets
    /// deep, and except for the post that closes a separator at the end of the structure.
    /// </summary>
    public enum DynamicDepthPattern
    {
        /// <summary>The pallet-flow (Dinamico) recipe: at two deep, two end cabeceras back to back.</summary>
        PalletFlow = 0,

        /// <summary>
        /// The Push Back recipe: at two deep, cabecera at the entrance, then a separator closed by a post. That closing post
        /// stands inside the structure, turned inward like the rear post of a cabecera (Owner, 2026-12-09).
        /// </summary>
        PushBack = 1
    }
}
