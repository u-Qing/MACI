#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

namespace CyberInvasion
{
    /// <summary>
    /// 把 Game 視窗的畫面與遊戲聲音錄成 MP4（只在編輯器）。遊戲以固定的影格時間推進，錄影比較慢也不會掉格；
    /// 錄影期間喇叭沒有聲音，聲音直接寫進檔案。
    /// </summary>
    public class VideoCapture : MonoBehaviour
    {
        public const int Fps = 30;

        private string _path;
        private MediaEncoder _encoder;
        private int _channels;
        private int _frames;
        private float _realStart;
        private float _unscaledStart;
        private float _volume;
        private int _vSync;
        private int _frameRate;
        private bool _recording;

        /// <summary>目前影片的長度（秒）。</summary>
        public float Seconds
        {
            get { return _frames / (float)Fps; }
        }

        public static VideoCapture Begin(string path)
        {
            var capture = new GameObject("VideoCapture").AddComponent<VideoCapture>();
            DontDestroyOnLoad(capture.gameObject);
            capture._path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(capture._path));
            capture.Open();
            return capture;
        }

        private void Open()
        {
            _volume = AudioListener.volume;
            _vSync = QualitySettings.vSyncCount;
            _frameRate = Application.targetFrameRate;
            AudioListener.volume = 1f;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Fps; // 選單動畫用真實時間，盡量讓兩者一致
            Time.captureFramerate = Fps;
            _channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            AudioRenderer.Start();
            _realStart = Time.realtimeSinceStartup;
            _unscaledStart = Time.unscaledTime;
            _recording = true;
            StartCoroutine(Record());
        }

        private IEnumerator Record()
        {
            var end = new WaitForEndOfFrame();
            while (_recording)
            {
                yield return end;
                if (_recording)
                {
                    AddFrame();
                }
            }
        }

        private void AddFrame()
        {
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            if (_encoder == null)
            {
                _encoder = Create(shot.width, shot.height);
            }

            Texture2D frame = shot;
            if (shot.format != TextureFormat.RGBA32)
            {
                frame = new Texture2D(shot.width, shot.height, TextureFormat.RGBA32, false);
                frame.SetPixels32(shot.GetPixels32());
                frame.Apply(false);
            }

            _encoder.AddFrame(frame);
            if (frame != shot)
            {
                Destroy(frame);
            }

            Destroy(shot);
            int samples = AudioRenderer.GetSampleCountForCaptureFrame();
            if (samples > 0)
            {
                using (var buffer = new NativeArray<float>(samples * _channels, Allocator.Temp))
                {
                    AudioRenderer.Render(buffer);
                    _encoder.AddSamples(buffer);
                }
            }

            _frames++;
        }

        private MediaEncoder Create(int width, int height)
        {
            var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes
            {
                gopSize = Fps * 2,
                numConsecutiveBFrames = 2,
                profile = UnityEditor.VideoEncodingProfile.H264High
            })
            {
                frameRate = new MediaRational(Fps),
                width = (uint)width,
                height = (uint)height,
                targetBitRate = 10000000
            };
            var audio = new AudioTrackAttributes
            {
                sampleRate = new MediaRational(AudioSettings.outputSampleRate),
                channelCount = (ushort)_channels,
                language = "zh"
            };
            return new MediaEncoder(_path, video, audio);
        }

        public void Finish()
        {
            if (!_recording)
            {
                return;
            }

            _recording = false;
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            QualitySettings.vSyncCount = _vSync;
            Application.targetFrameRate = _frameRate;
            AudioListener.volume = _volume;
            if (_encoder != null)
            {
                _encoder.Dispose();
                _encoder = null;
            }

            Debug.Log(string.Format("[Film] {0}：{1:F1} 秒，錄製花 {2:F1} 秒，真實時間的動畫走了 {3:F1} 秒", Path.GetFileName(_path), Seconds,
                Time.realtimeSinceStartup - _realStart, Time.unscaledTime - _unscaledStart));
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            Finish();
        }
    }
}
#endif
