using UnityEngine;

namespace PatrickGamedev.Core
{
    public interface ISpatialFilter
    {
        bool Accept(int index, Vector2 position);
    }
}
