using UnityEngine;


public class SpriteManager : MonoBehaviour
{
    public static SpriteManager Instance { get; private set; }

    [Header("카드 스프라이트 (52장, ID순)")]
    [SerializeField] private Sprite[] cardSprites;

    [Header("카드 뒷면")]
    [SerializeField] private Sprite cardBackSprite;

    [Header("아바타 스프라이트")]
    [SerializeField] private Sprite[] avatarSprites;
    
    [Header("알 수 없는 아바타 (매칭 대기 시 ???)")]
    [SerializeField] private Sprite unknownAvatarSprite;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }


    public Sprite GetCardSprite(int cardId)
    {
        if (cardSprites == null || cardId < 0 || cardId >= cardSprites.Length)
        {
            return null;
        }
        return cardSprites[cardId];
    }

    public Sprite GetBackSprite()
    {
        return cardBackSprite;
    }



    public Sprite GetAvatarSprite(int avatarIndex)
    {
        if (avatarSprites == null || avatarSprites.Length == 0)
        {
            return null;
        }
        
        int idx = Mathf.Clamp(avatarIndex, 0, avatarSprites.Length - 1);
        return avatarSprites[idx];
    }

    public Sprite GetUnknownAvatarSprite()
    {
        return unknownAvatarSprite;
    }

    public int AvatarCount => avatarSprites?.Length ?? 0;

}




