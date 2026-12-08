using UnityEngine;
using UnityEngine.EventSystems;
public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
   public float hoverScale = 1.20f;
   public float speed= 1f;
   Vector3 normalScale;
   Vector3 targetScale;

   void Start()
   {
    normalScale= transform.localScale;
    targetScale = normalScale;

   }

   public void OnPointerEnter(PointerEventData eventData)
   {
    targetScale = normalScale*hoverScale;
   }
    public void OnPointerExit(PointerEventData eventData)
   {
    targetScale = normalScale;
   }

    // Update is called once per frame
    void Update()
    {
        transform.localScale=Vector3.MoveTowards(transform.localScale, targetScale,speed*Time.unscaledDeltaTime);
    }
}
