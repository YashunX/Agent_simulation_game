using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource sfxSource; // 効果音用
    public AudioSource bgmSource; // BGM用

    [Header("効果音")]
    public AudioClip shopBuildSound; // 決定ボタンを押す52.mp3
    public AudioClip moneySound; // レジスターで精算.mp3
    public AudioClip clearSound; // ラッパのファンファーレ.mp3
    public AudioClip gameOverSound; // 落ち込む.mp3
    public AudioClip errorSound; // キャンセル2.mp3
    public AudioClip warningSound; // 警告音1.mp3

    [Header("BGM")]
    public AudioClip bgmClip; // BGM.mp3

    private void Awake()
    {
        // シングルトンパターン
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

    private void Start()
    {
        // BGMの設定（再生はしない）
        if (bgmSource != null && bgmClip != null)
        {
            bgmSource.clip = bgmClip;
            bgmSource.loop = true;
            bgmSource.volume = 0.3f; // BGMは少し小さめ
            // 自動再生しない（GameManagerから呼ばれる）
        }
    }
    
    // BGMを開始
    public void PlayBGM()
    {
        if (bgmSource != null && !bgmSource.isPlaying)
        {
            bgmSource.Play();
        }
    }
    
    // BGMを停止
    public void StopBGM()
    {
        if (bgmSource != null)
        {
            bgmSource.Stop();
        }
    }

    // 店舗建設音
    public void PlayShopBuildSound()
    {
        PlaySound(shopBuildSound);
    }

    // お金が入る音
    public void PlayMoneySound()
    {
        PlaySound(moneySound);
    }

    // ゲームクリア音
    public void PlayClearSound()
    {
        PlaySound(clearSound);
    }

    // ゲームオーバー音
    public void PlayGameOverSound()
    {
        PlaySound(gameOverSound);
    }

    // エラー音
    public void PlayErrorSound()
    {
        PlaySound(errorSound);
    }

    // 警告音
    public void PlayWarningSound()
    {
        PlaySound(warningSound);
    }

    // 効果音を再生
    private void PlaySound(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // BGMの音量調整
    public void SetBGMVolume(float volume)
    {
        if (bgmSource != null)
        {
            bgmSource.volume = volume;
        }
    }

    // 効果音の音量調整
    public void SetSFXVolume(float volume)
    {
        if (sfxSource != null)
        {
            sfxSource.volume = volume;
        }
    }
}
