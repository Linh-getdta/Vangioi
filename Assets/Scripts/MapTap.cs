using UnityEngine;
using UnityEngine.EventSystems;
// Chuyển tọa độ chạm trên bản đồ sang tọa độ thế giới Trái Đất.
public class MapTap:MonoBehaviour,IPointerClickHandler {
    [System.NonSerialized]public WorldGame owner;
    public void OnPointerClick(PointerEventData e){
        var r=(RectTransform)transform;
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(r,e.position,e.pressEventCamera,out var p))
            owner.MapPoint(new Vector2(p.x*86/r.rect.width,p.y*56/r.rect.height));
    }
}
