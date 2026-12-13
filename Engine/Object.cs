using System.Numerics;
using Silk.NET.Maths;

namespace BreadEngine.Engine
{
    public abstract class Object
    {
        public abstract void OnSceneStart();
        public abstract void Update();
        public abstract void OnSceneClose();
        public abstract void OnEnable();
        public abstract void OnDisable();
    }
}
