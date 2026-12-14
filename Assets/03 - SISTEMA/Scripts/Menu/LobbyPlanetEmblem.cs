using UnityEngine;

// The physical emblem identifies the destination at a distance; its name appears only nearby.
public sealed class LobbyPlanetEmblem : MonoBehaviour
{
    public string destination;
    public Transform portal;
    void OnGUI()
    {
        if (!portal || Time.timeScale <= 0 || LobbyOpening.IsActive || LobbyReturnArrival.IsActive) return;
        var camera = Camera.main;
        if (!camera || Vector3.Distance(camera.transform.position, portal.position) > 12f) return;
        var point = camera.WorldToViewportPoint(transform.position);
        if (point.z <= 0 || point.x < .08f || point.x > .92f) return;
        float scale = Mathf.Clamp(Screen.height / 900f, .7f, 1.5f) * GamePreferences.TextMultiplier;
        var style = new GUIStyle(GUI.skin.label) {font = GameTypography.Body, fontSize = Mathf.RoundToInt(21*scale), alignment = TextAnchor.MiddleCenter};
        style.normal.textColor = new Color(.95f,.90f,.77f);
        var rect = new Rect((Screen.width-360*scale)*.5f,Screen.height-150*scale,360*scale,40*scale);
        var old=GUI.color; GUI.color=new Color(0,0,0,.55f); GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old;
        GUI.Label(rect,destination,style);
    }
}
