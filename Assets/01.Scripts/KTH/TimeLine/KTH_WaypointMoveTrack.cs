using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackColor(0.3f, 0.8f, 0.4f)]
[TrackBindingType(typeof(Transform))]
[TrackClipType(typeof(KTH_WaypointMoveClip))]
public class KTH_WaypointMoveTrack : TrackAsset
{
    public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
    {
        Transform target = director.GetGenericBinding(this) as Transform;
        if (target != null)
        {
            GameObject go = target.gameObject;
            driver.AddFromName<Transform>(go, "m_LocalPosition.x");
            driver.AddFromName<Transform>(go, "m_LocalPosition.y");
            driver.AddFromName<Transform>(go, "m_LocalPosition.z");
            driver.AddFromName<Transform>(go, "m_LocalRotation.x");
            driver.AddFromName<Transform>(go, "m_LocalRotation.y");
            driver.AddFromName<Transform>(go, "m_LocalRotation.z");
            driver.AddFromName<Transform>(go, "m_LocalRotation.w");
        }

        base.GatherProperties(director, driver);
    }
}
