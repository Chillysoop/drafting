using GreenFlag.View;
using UnityEngine;

namespace GreenFlag.Presentation
{
    /// <summary>
    /// Builds a track in the current look from the art code (step 45, TrackArt): mown grass, textured asphalt and apron, pit
    /// road with stall boxes, the pit wall and crew carts, the SAFER barrier with sponsor boards and the catch fence, the
    /// grandstands full of fans, the flag stand, light towers, kerbs, trees and the infield name. Everything is generated from
    /// the sim's track data, so all ten tracks (and any added later) need no hand-made art. The harness's `art` command renders
    /// the same parts for the approval shots.
    /// </summary>
    public static class TrackBuilder
    {
        public static GameObject Build(TrackLayout l, LookDef look)
        {
            var root = new GameObject("Track " + l.Track.Id).transform;
            foreach (var part in TrackArt.Build(l, look)) Kit.Part(root, part);
            return root.gameObject;
        }
    }
}
