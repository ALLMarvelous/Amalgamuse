using UnityEngine;

namespace Amalgamuse.Utils;

internal sealed class ScopedFlag
{
    private int depth;
    private int frame = -1;

    internal bool IsSet => depth > 0 && frame == Time.frameCount;

    internal void Enter()
    {
        var now = Time.frameCount;
        if (frame != now)
        {
            depth = 0;
            frame = now;
        }

        depth++;
    }

    internal void Exit()
    {
        if (depth > 0) depth--;
    }
}