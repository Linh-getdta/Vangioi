using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using V=UnityEngine.Vector2;
using static VanGioi.Ink;

namespace VanGioi
{
    // Chuyển thao tác chạm trên joystick thành trục di chuyển chuẩn hóa.
    public sealed class TouchStick:MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public V axis;
        int finger=int.MinValue;
        public void OnPointerDown(PointerEventData data){
            if(finger!=int.MinValue)return;
            finger=data.pointerId;OnDrag(data);
        }
        public void OnDrag(PointerEventData data){
            if(finger!=data.pointerId)return;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,data.position,data.pressEventCamera,out var pt))return;
            axis=V.ClampMagnitude(pt/65f,1);knob.anchoredPosition=axis*65;
        }
        public void OnPointerUp(PointerEventData data){if(finger==data.pointerId)ResetStick();}
        public void ResetStick(){finger=int.MinValue;axis=V.zero;if(knob)knob.anchoredPosition=V.zero;}
        void OnDisable(){ResetStick();}
    }
}
