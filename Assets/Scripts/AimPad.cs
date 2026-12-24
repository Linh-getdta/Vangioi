using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using V=UnityEngine.Vector2;
using static VanGioi.Ink;

// Theo dõi cử chỉ kéo trên nút chiêu để tạo hướng tấn công.
public sealed class AimPad:MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler {
    [System.NonSerialized] public WorldGame owner;
    public int action;
    int finger=-999;
    public void OnPointerDown(PointerEventData e){if(finger==-999&&owner.StartAim(action))finger=e.pointerId;}
    public void OnDrag(PointerEventData e){
        if(finger==e.pointerId)owner.Point(action,(e.position-e.pressPosition)/GetComponentInParent<Canvas>().scaleFactor);
    }
    public void OnPointerUp(PointerEventData e){
        if(finger!=e.pointerId)return;
        finger=-999;owner.ReleaseAim(action);
    }
    void OnDisable(){finger=-999;}
}
public sealed partial class WorldGame {
    // Quản lý trạng thái ngắm, hướng chiêu và đường hiển thị tầm đánh.
    int aiming=-1;
    bool aimingKey,discardAim;
    V bearing;
    RectTransform sight,cancelAim;
    readonly Image[] ray=new Image[24];
    Text aimCaption;
    public bool StartAim(int i,bool fromKey=false){
        if(aiming>=0||panel!=0||me==null||frames==null||T<ready[i])return false;
        if(i==3&&me.learned<1||i==4&&(me.learned<2||me.path>=2)){Use(i);return false;}
        aiming=i;aimingKey=fromKey;discardAim=false;bearing=V.zero;return true;
    }
    public void Point(int action,V delta){
        if(action!=aiming)return;
        discardAim=!aimingKey&&delta.magnitude>265;
        bearing=delta.magnitude<22?V.zero:new V(delta.x/116,delta.y/91).normalized;
    }
    public void ReleaseAim(int n){
        if(aiming!=n)return;
        int param=bearing==V.zero?0:Aim.Pack(bearing);
        CancelSight();
        if(!discardAim)Use(n,param);
    }
    void CancelSight(){
        aiming=-1;aimingKey=false;
        if(sight)sight.gameObject.SetActive(false);
        if(cancelAim)cancelAim.gameObject.SetActive(false);
    }
    void Sight(){
        if(aiming<0||!figures.TryGetValue(frames[0].id,out var p))return;
        var mouse=UnityEngine.InputSystem.Mouse.current;
        if(aimingKey&&mouse!=null){
            V cursor=(mouse.position.ReadValue()-new V(Screen.width,Screen.height)*.5f)/canvas.GetComponent<Canvas>().scaleFactor;
            Point(aiming,cursor-world.anchoredPosition-p.pos*world.localScale.x);
            if(mouse.rightButton.wasPressedThisFrame){CancelSight();return;}
        }
        if(!sight){
            sight=Layer(world,"Tầm ngắm");
            for(int j=0;j<ray.Length;j++)ray[j]=Pic(sight,bar,0,0,0,0,Jade);
            cancelAim=Layer(hud,"Ngắm");
            aimCaption=Shadow(Txt(cancelAim,"",0,-256,1050,23,Ivory,true));
        }
        sight.anchoredPosition=p.pos;
        cancelAim.gameObject.SetActive(true);sight.gameObject.SetActive(bearing!=V.zero);
        aimCaption.text=discardAim?"Thả để hủy":aimingKey?"Thả phím để tung chiêu   •   Chuột phải để hủy":"Kéo để ngắm   •   Thả để dùng   •   Kéo xa để hủy";
        if(bearing==V.zero)return;
        Act op=(Act)aiming;bool cone=Aim.Fan(op,me.path);
        Color c=discardAim?Red:op==Act.Roll?Jade:Trails[me.path];aimCaption.color=discardAim?Red:Ivory;
        float reach=Aim.Reach(op,me.path);
        V side=new V(-bearing.y,bearing.x);
        for(int j=0;j<ray.Length;j++){
            float t=(j-11.5f)/11.5f;
            V start=V.zero,end;
            if(cone)end=(V)(Quaternion.Euler(0,0,35*t)*(Vector3)bearing)*reach;
            else{start=side*t*(op==Act.Roll?.36f:Aim.Width(op)*.5f);end=start+bearing*reach;}
            V v=Plane(end-start);
            var r=ray[j].rectTransform;r.anchoredPosition=Plane((start+end)*.5f);r.sizeDelta=new V(v.magnitude,j==0||j==23?6:10);
            r.localEulerAngles=Vector3.forward*(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
            ray[j].color=Alpha(c,j==0||j==23?.95f:.19f);
        }
    }
}
