#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>可选的员工会话。仅挂在主菜单下，未登录时不发出任何请求。</summary>
    public sealed partial class EmployeeLogin : MonoBehaviour
    {
        [Serializable]
        private class LoginData
        {
            public string username, password;
            public string role = "employee";
        }

        [Serializable]
        private class Account
        {
            public int id = 0;
            public string username = "", token = "", name = "", position = "";
        }

        private static readonly Color Green = TrainingView.Green;
        private static readonly Color Pale = TrainingView.Mint;
        private static readonly Vector2 Center = new Vector2(.5f, .5f);
        private const string LocalServer = "http://127.0.0.1:5186";
        private const string ServerKey = "Studio.Server";
        private HttpClient Client;
        private string server;

        private static HttpClient Connect(string origin)
        {
            return new HttpClient(new HttpClientHandler
            {
                UseProxy = false, AllowAutoRedirect = false, UseCookies = false
            })
            {
                BaseAddress = new Uri(origin + "/api/"),
                Timeout = TimeSpan.FromSeconds(10)
            };
        }

        private static bool TryServer(string input, out string origin)
        {
            origin = input.Trim();
            if (origin.EndsWith("/", StringComparison.Ordinal)) origin = origin.Substring(0, origin.Length-1);
            if (origin == LocalServer) return true;
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.HostNameType != UriHostNameType.Dns ||
                uri.IsLoopback || uri.UserInfo.Length != 0 ||
                !string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
                return false;
            origin = uri.GetLeftPart(UriPartial.Authority);
            return true;
        }

        private TMP_FontAsset font;
        private TMP_InputField username, password;
        private TMP_Text entry, hint, heading, action;
        private GameObject shade, fields, preferences;
        private Button confirm;
        private Account account;
        private bool pending;
        private float nextCheck;
        private int generation;

        public string EmployeeName => account?.name;
        public string Position => account?.position;

        public static void Mount(GameObject panel, TrainingAppFlowController flow)
        {
            var sample = panel.GetComponentInChildren<TMP_Text>(true);
            if (!sample || !sample.font || panel.TryGetComponent<EmployeeLogin>(out _)) return;
            var login = panel.AddComponent<EmployeeLogin>();
            login.font = sample.font;
            login.Build();
            login.BindLearning(flow);
        }

        private void Build()
        {
            var button = MakeButton(transform, "EmployeeAccount", "员工登录", 0, 0, 290, Green, Color.white, Open);
            entry = button.GetComponentInChildren<TMP_Text>();
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-36, -36);

            if (!TryServer(PlayerPrefs.GetString(ServerKey, LocalServer), out server))
                server = LocalServer;
            Client = Connect(server);
            BuildPreferences();
            var layer = Box(transform, "EmployeeModal", 0, 0, 0, 0, new Color32(11,36,30,228));
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            shade = layer.gameObject;
            var card = Box(layer, "LoginCard", 0, 0, 650, 706, Color.white);
            heading = Label(card, "员工登录", 0, 259, 500, 68, 38, Green);
            heading.fontStyle=FontStyles.Bold;
            fields = Box(card, "Fields", 0, 77, 510, 214, Color.clear).gameObject;
            username = Field("Username", "员工账号", 58, false);
            password = Field("Password", "登录密码", -58, true);
            username.text=PlayerPrefs.GetString("Studio.Employee","");
            var remember=MakeButton(fields.transform,"Remember","", -133,-158,225,Color.clear,Green,()=>{
                rememberName=!rememberName;
                if(!rememberName) PlayerPrefs.DeleteKey("Studio.Employee");
                RememberLabel();
            });
            rememberText=remember.GetComponentInChildren<TMP_Text>();
            rememberName=username.text.Length>0;
            RememberLabel();
            MakeButton(fields.transform,"Forgot","忘记密码？",145,-158,210,Color.clear,Green,
                ()=>hint.text="请联系培训管理员重置登录密码。");
            hint = Label(card, "", 0, -138, 536, 48, 21, Green);
            MakeButton(card, "CloseLogin", "返回主界面", 0, -290, 500, Pale, Green, Close);
            confirm = MakeButton(card, "SubmitLogin", "登录并查看任务", 0, -206, 500, Green, Color.white, Submit);
            action = confirm.GetComponentInChildren<TMP_Text>();
            shade.SetActive(false);
        }

        private bool rememberName;
        private TMP_Text rememberText;
        private void RememberLabel()=>rememberText.text=(rememberName?"[√]  ":"[  ]  ")+"记住账号";

        private void BuildPreferences()
        {
            var layer=Box(transform,"Preferences",0,0,0,0,new Color32(11,36,30,230));
            layer.anchorMin=Vector2.zero;
            layer.anchorMax=Vector2.one;
            preferences=layer.gameObject;
            var card=Box(layer,"Controls",0,0,810,660,Color.white);
            Label(card,"实训设置",0,260,550,64,36,Green).fontStyle=FontStyles.Bold;
            Label(card,"播放音量",-246,165,190,62,24,Green);
            var volume=Label(card,"",100,165,135,62,24,Green);
            void Adjust(int step)
            {
                AudioListener.volume=Mathf.Clamp01(AudioListener.volume+step*.1f);
                volume.text=Mathf.RoundToInt(AudioListener.volume*100)+"%";
            }
            MakeButton(card,"Quieter","−",-24,165,80,Pale,Green,()=>Adjust(-1));
            MakeButton(card,"Louder","+",224,165,80,Pale,Green,()=>Adjust(1));
            Label(card,"服务器地址", -250, 75, 190, 50, 24, Green);
            var area = Box(card,"ServerAddress",0,12,690,66,Pale);
            var viewport = Box(area,"Viewport",0,0,650,58,Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            var value = Label(viewport,"",0,0,650,58,22,Green);
            value.alignment = TextAlignmentOptions.MidlineLeft;
            value.overflowMode = TextOverflowModes.Overflow;
            var address = area.gameObject.AddComponent<TMP_InputField>();
            address.targetGraphic = area.GetComponent<Image>();
            address.richText = false;
            address.textViewport = viewport;
            address.textComponent = value;
            address.characterLimit = 260;
            var status = Label(card,"",0,-65,730,60,21,TrainingView.Muted);
            void Apply(string input)
            {
                if (!TryServer(input,out var target))
                {
                    status.text = "请输入 HTTPS 域名，例如 https://training.example.com";
                    return;
                }
                if (target != server)
                {
                    if (account != null || pending || sending.Count > 0 || activeAttempt != null)
                    {
                        status.text = "请退出员工账号并等当前提交结束后再切换。";
                        return;
                    }
                    CloseLearning();
                    Client.Dispose();
                    server = target;
                    Client = Connect(server);
                    unsent.Clear();
                    withdrawn.Clear();
                    username.text = password.text = "";
                    entry.text = LoginCaption;
                    PlayerPrefs.SetString(ServerKey,server);
                    PlayerPrefs.Save();
                }
                address.text = server;
                status.text = "已保存地址。请登录验证连接。";
            }
            MakeButton(card,"LocalServer","恢复本机", -232,-156,202,Pale,Green,()=>Apply(LocalServer));
            MakeButton(card,"SaveServer","保存地址",0,-156,202,Green,Color.white,()=>Apply(address.text));
            MakeButton(card,"CloseSettings","完成",232,-156,202,Pale,Green,()=>preferences.SetActive(false));
            Label(card,"切换前请退出账号。待同步记录会保留在原服务器对应的目录。",0,-247,730,54,20,TrainingView.Muted);
            var settings=MakeButton(transform,"OpenSettings","设置",0,0,146,Color.clear,Color.white,()=>{
                Adjust(0);
                address.text = server;
                status.text = server == LocalServer ? "当前使用本机服务" : "当前使用远程服务";
                layer.SetAsLastSibling();
                preferences.SetActive(true);
            });
            TrainingView.Place(settings.transform,-636,26,146,64,Vector2.one);
            preferences.SetActive(false);
        }

        private void Open()
        {
            shade.transform.SetAsLastSibling();
            shade.SetActive(true);
            fields.SetActive(account == null);
            heading.text = account == null ? "登录实训中心" : entry.text;
            action.text = account == null ? "登录并查看任务　→" : "退出账号";
            hint.text = account == null ? "使用店长创建的账号登录，也可返回主菜单直接练习。" : "当前账号已登录";
            if (account == null && unsent.Count>0)
                hint.text = "有学习记录待同步，请在关闭程序前重新登录原账号。";
            if (account == null && server != LocalServer && unsent.Count == 0)
                hint.text = "远程服务 · " + Client.BaseAddress.Host;
            if (account == null) username.ActivateInputField();
        }

        private void Close()
        {
            CloseLearning();
            generation++;
            pending = false;
            confirm.interactable = true;
            password.text = "";
            shade.SetActive(false);
        }

        private void OnDisable()
        {
            if (preferences) preferences.SetActive(false);
            if (shade) Close();
            nextCheck = 0;
        }

        private void Update()
        {
            if (!shade || traceEscapeFrame==Time.frameCount || learningFlow && learningFlow.Reviewing) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if(preferences && preferences.activeSelf && kb!=null && kb.escapeKey.wasPressedThisFrame) preferences.SetActive(false);
            if (learningPanel && learningPanel.activeSelf && kb != null && kb.escapeKey.wasPressedThisFrame &&
                !GetComponentInChildren<ProcedurePlayer>())
                CloseLearning();
            if (shade.activeSelf && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
            if (account != null && !pending && Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 60;
                _ = Validate(account);
            }
        }

        private static async Task<bool> Send(HttpClient client, Account user, bool logout)
        {
            using var request = new HttpRequestMessage(logout ? HttpMethod.Post : HttpMethod.Get, logout ? "logout" : "me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", user.token);
            try
            {
                using var response = await client.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is ObjectDisposedException) { return false; }
        }

        private async Task Validate(Account current)
        {
            bool valid = await Send(Client, current, false);
            if (!this || account != current || valid) return;
            account = null;
            ShowLearningEntry();
            entry.text = LoginCaption;
            if (shade.activeSelf)
            {
                Open();
                hint.text = "登录失效或服务已断开，请重新登录。";
            }
        }

        private async void Submit()
        {
            if (pending) return;
            if (account != null)
            {
                _ = Send(Client, account, true);
                account = null;
                ShowLearningEntry();
                entry.text = LoginCaption;
                username.text = "";
                Close();
                return;
            }

            var login = new LoginData { username = username.text.Trim(), password = password.text };
            if (login.username.Length == 0 || login.password.Length == 0)
            {
                hint.text = "请填写账号和密码。";
                return;
            }
            int current = ++generation;
            pending = true;
            confirm.interactable = false;
            hint.text = "正在验证账号…";
            try
            {
                using var body = new StringContent(JsonUtility.ToJson(login), Encoding.UTF8, "application/json");
                var client = Client;
                using var response = await client.PostAsync("login", body);
                var json = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    if (this && current == generation)
                        hint.text = response.StatusCode == HttpStatusCode.Unauthorized
                            ? "请核对员工账号、密码及启用状态。"
                            : (int)response.StatusCode == 429 ? "尝试过于频繁，请稍后重试。" : "服务暂时不可用，请稍后重试。";
                    return;
                }
                var user = JsonUtility.FromJson<Account>(json);
                if (user == null || string.IsNullOrEmpty(user.token)) throw new HttpRequestException();
                if (!this || current != generation)
                {
                    _ = Send(client, user, true);
                    return;
                }
                if(rememberName) PlayerPrefs.SetString("Studio.Employee",login.username);
                account = user;
                ShowLearningEntry();
                nextCheck = Time.unscaledTime + 60;
                string job = user.position == "hall" ? "前厅" : user.position == "kitchen" ? "后厨" : "综合岗位";
                entry.text = job + "  ·  " + user.name;
                Close();
                Load(false);
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is ArgumentException || e is ObjectDisposedException)
            {
                if (this && current == generation) hint.text = "无法连接培训服务，请检查设置中的服务器地址。";
            }
            finally
            {
                if (this && current == generation)
                {
                    pending = false;
                    confirm.interactable = true;
                    password.text = "";
                }
            }
        }

        private TMP_InputField Field(string key, string placeholder, int y, bool secret)
        {
            var root = Box(fields.transform, key, 0, y, 500, 72, Pale);
            Label(root, placeholder, -183, 0, 128, 58, 21, Green);
            var area = Box(root, "Text Area", 60, 0, 350, 60, Color.clear);
            area.gameObject.AddComponent<RectMask2D>();
            var value = Label(area, "", 0, 0, 350, 60, 24, Green);
            value.alignment = TextAlignmentOptions.MidlineLeft;
            value.overflowMode = TextOverflowModes.Overflow;
            var input = root.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = value;
            input.targetGraphic = root.GetComponent<Image>();
            input.characterLimit = secret ? 64 : 32;
            input.richText = false;
            if (secret) input.contentType = TMP_InputField.ContentType.Password;
            input.onSubmit.AddListener(_ => { if (secret) Submit(); else password.ActivateInputField(); });
            return input;
        }

        private static RectTransform Box(Transform parent,string key,int x,int y,int w,int h,Color color)
        {
            var obj = new GameObject(key,typeof(RectTransform),typeof(Image));
            var r = (RectTransform)obj.transform;
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Center;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
            obj.GetComponent<Image>().color = color;
            return r;
        }

        private TMP_Text Label(Transform parent,string text,int x,int y,int w,int h,int size,Color color)
        {
            var t = new GameObject("Text",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent,false);
            t.rectTransform.sizeDelta = new Vector2(w,h);
            t.rectTransform.anchoredPosition = new Vector2(x,y);
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.richText = false;
            t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.text = text;
            return t;
        }

        private Button MakeButton(Transform parent,string key,string caption,int x,int y,int w,
            Color bg,Color fg,UnityEngine.Events.UnityAction click)
        {
            var rect = Box(parent,key,x,y,w,64,bg);
            var b = rect.gameObject.AddComponent<Button>();
            b.targetGraphic = rect.GetComponent<Image>();
            TrainingView.Feedback(b);
            b.onClick.AddListener(click);
            Label(rect,caption,0,0,w-14,48,23,fg).textWrappingMode = TextWrappingModes.NoWrap;
            return b;
        }
    }
}
#endif
