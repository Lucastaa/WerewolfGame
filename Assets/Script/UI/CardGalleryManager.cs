using DanielLochner.Assets.SimpleScrollSnap;
using UnityEngine;
using UnityEngine.UI;

public class CardGalleryManager : MonoBehaviour
{
    public SimpleScrollSnap scrollSnap;
    public GameObject panelGallery;              
    public GameObject cardPrefab;                
    public Transform gridParent;                 
    public Sprite[] cardSprites;                 

    void Start()
    {
        if (panelGallery != null) 
        {
            Debug.Log("PanelGallery is hiding");
            panelGallery.SetActive(false);
        }
        else
        {
            Debug.Log("PanelGallery is null");
        }
    }

    public void ShowGallery()
    {
        if (gridParent != null && cardPrefab != null) 
        {
            if (scrollSnap != null)
            {
                while (gridParent.childCount > 0) {
                    DestroyImmediate(gridParent.GetChild(0).gameObject);
                }
            }

            foreach (Sprite sprite in cardSprites)
            {
                GameObject card = Instantiate(cardPrefab, gridParent);
                card.transform.localScale = Vector3.one;
                card.GetComponentInChildren<Image>().sprite = sprite;
            }

            if (scrollSnap != null)
            {
                scrollSnap.Setup();
            }

            panelGallery.SetActive(true);
        }
    }
    public void HideGallery()
    {
        if (panelGallery != null) 
        {
            panelGallery.SetActive(false);
            Debug.Log("Gallery hidden");
        }
        else
        {
            Debug.Log("Panel Gallery is null");
        }
    }
    public void ToggleGallery()
    {
        if (panelGallery != null) 
        {
            if (panelGallery.activeSelf)
            {
                HideGallery();
            }
            else
            {
                ShowGallery();
            }
        }
        else
        {
            Debug.Log("Panel Gallery is null");
        }
    }
}
