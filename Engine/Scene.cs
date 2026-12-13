namespace BreadEngine.Engine
{
    public abstract class Scene
    {
        public abstract void Load();
        public abstract void Update();
        public abstract void Render();
        public abstract void Unload();
    }
}