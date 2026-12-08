namespace AstralDeep.Core
{
    /// <summary>
    /// A self-contained part of the game that <see cref="GameModeManager"/> can switch on and off.
    /// A mode that has exited must not run anything: no Update work, input or camera.
    /// </summary>
    public interface IGameMode
    {
        GameModeId Id { get; }

        /// <summary>Called once, before any Enter. Set up input and build anything that lives for the whole session here.</summary>
        void Initialize(GameModeManager manager);

        void Enter(ModeContext context);

        /// <summary>Must be safe to call on a mode that was never entered.</summary>
        void Exit();
    }
}
