namespace Bubbling.Game.Boot
{
    /// <summary>The one entry component on a root object of the Planet map or a Level scene; Boot calls <see cref="Init"/> once the scene is loaded.</summary>
    public interface ISceneEntry
    {
        /// <summary>Receives the Boot services and passes on the ones this scene needs.</summary>
        void Init(BootServices services);
    }
}
