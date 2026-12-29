using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Firebase;
using Firebase.Auth;

public class LoginUI : MonoBehaviour
{
    [Header("다음 Scene 로드")]
    [SerializeField] private string _nextSceneName;
    [Header("UI 세팅")]
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private TMP_InputField _nameInput;
    [SerializeField] private Button _signUpButton;
    [SerializeField] private Button _loginButton;
    [SerializeField] private TextMeshProUGUI _statusText;
    [Header("로그인 후 UI 세팅")]
    [SerializeField] private GameObject _signInPanel;
    [SerializeField] private TextMeshProUGUI _signedInText;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _logoutButton;
    [Header("이메일 인증 UI 세팅")]
    [SerializeField] private GameObject _verifyPanel;
    [SerializeField] private TextMeshProUGUI _verifyText;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _resendButton;
    [SerializeField] private Button _verifyLogOutButton;
    
    private FirebaseAuth _auth;

    private void OnEnable() => BindButtonEvents();
    private async void Start() => await InitFirebaseAsync();

    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindAuthEvents();

    private void BindButtonEvents()
    {
        _signUpButton.onClick.AddListener(OnSignupButtonClicked);
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
        _logoutButton.onClick.AddListener(OnLogOutButtonClicked);
        _checkButton.onClick.AddListener(OnCheckButtonClicked);
        _resendButton.onClick.AddListener(OnResendButtonClicked);
        _verifyLogOutButton.onClick.AddListener(OnLogOutButtonClicked);
        /*// 닉네임 중복 체크를 이것만 갖다가 하기엔 힘듦. 그래서 이렇게 안 쓸 수도 있다.
        FirebaseAuth.DefaultInstance.CurrentUser.DisplayName*/
        _playButton.onClick.AddListener(OnPlayButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _signUpButton.onClick.RemoveListener(OnSignupButtonClicked);
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
        _logoutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _checkButton.onClick.RemoveListener(OnCheckButtonClicked);
        _resendButton.onClick.RemoveListener(OnResendButtonClicked);
        _verifyLogOutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _playButton.onClick.RemoveListener(OnPlayButtonClicked);
    }

    private void BindAuthEvents()
    {
        _auth.StateChanged += HandleStateChanged;
    }

    private void UnbindAuthEvents()
    {
        _auth.StateChanged -= HandleStateChanged;
    }

    private void OnLogOutButtonClicked()
    {
        // 로그 아웃 처리
        _auth.SignOut();
        // Input field 초기화
        _emailInput.text = "";
        _passwordInput.text = "";
        _statusText.text = "Log Out";
        _verifyText.text = "Verify User Email";
        Debug.Log("LoginUI: 로그아웃되었음");
    }
    
    private void HandleStateChanged(object sender, EventArgs e)
    {
        ShowAuthState();
    }

    private void ShowAuthState()
    {
        FirebaseUser user = _auth.CurrentUser; // 로그인 가정
        bool isLogIn = user != null;
        bool isVerified = isLogIn && user.IsEmailVerified; // 인증 여부 확인
        
        /*_loginPanel.SetActive(!isLogIn); // 로그인이 되면 안보여야 한다
        _signInPanel.SetActive(isLogIn); // 로그인이 되면 보여야 한다.*/
        _loginPanel.SetActive(!isLogIn); // 로그인 안됐을 떄.
        _verifyPanel.SetActive(isLogIn && !isVerified); // 로그인 됐을 때, 인증은 안됐을 때.
        _signInPanel.SetActive(isVerified); // 로그인 됐을 때, 인증까지 됐을 때.
        
        if (!isLogIn) return; // 로그인이 안되었을 경우
        
        string userName = string.IsNullOrEmpty(user.DisplayName) ? user.Email : user.DisplayName;
        _signedInText.text = $"Welcome {userName}";
    }

    private async Task SetDisplayNameAsync(FirebaseUser user, string name)
    {
        UserProfile profile = new();
        profile.DisplayName = name;
        
        await user.UpdateUserProfileAsync(profile);
    }

    private async void OnSignupButtonClicked()
    {
        // 플레이어 이름 설정    
        string playerName = _nameInput.text.Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            _statusText.text = "Enter a Name";
            return;
        }
        
        SetButtonInteractable(false);
        _statusText.text = "Signing Up..";
        
        try
        {
           AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(
                                     _emailInput.text.Trim(),
                                     _passwordInput.text.Trim()
                                     );
            
           await SetDisplayNameAsync(result.User, playerName);
           ShowAuthState();
           await SendVerificationMailAsync(result.User);
            Debug.Log($"LoginUI: 가입 완료 - {result.User.UserId}/ {result.User.DisplayName}");
            _statusText.text = "";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI: 가입 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _statusText.text = "Sign Up Failed";
        }
        
        SetButtonInteractable(true);
    }

    private async void OnLoginButtonClicked()
    {
        SetButtonInteractable(false);
        _statusText.text = "Log In Progress..";

        try
        {
            AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(
                                      _emailInput.text.Trim(),
                                      _passwordInput.text.Trim()
                                      );
            
            Debug.Log($"LoginUI: 로그인 완료 - {result.User.UserId}");
            _statusText.text = "";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI: 로그인 실패 - {(AuthError)e.ErrorCode} / {e.Message})");
            _statusText.text = "Log In Failed";
        }
        
        SetButtonInteractable(true);
    }

    private async void OnCheckButtonClicked()
    {
        SetButtonInteractable(false);

        try
        {
            await _auth.CurrentUser.ReloadAsync(); // 다시 불러오기
            if (!_auth.CurrentUser.IsEmailVerified)
            {
                _verifyText.text = "Not Verified Email";
            }
            
            ShowAuthState();
        }
        catch (FirebaseException e)
        {
            Debug.Log($"LoginUI: 인증 확인 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = "Failed to check Email";
        }    
        
        SetButtonInteractable(true);
    }

    private async void OnResendButtonClicked()
    {
        SetButtonInteractable(false);
        await SendVerificationMailAsync(_auth.CurrentUser);
        SetButtonInteractable(true);
    }

    private void OnPlayButtonClicked()
    {
        FirebaseUser user = _auth?.CurrentUser;
        if (user == null || !user.IsEmailVerified) return; // 인증된 유저만 입장

        if (string.IsNullOrEmpty(_nextSceneName))
        {
            Debug.LogError("LoginUI: 다음 Scene 이름이 비어 있음");
            return;
        }

        _playButton.interactable = false; // 중복 클릭 방지
        SceneManager.LoadScene(_nextSceneName);
    }

    private async Task SendVerificationMailAsync(FirebaseUser user)
    {
        try
        {
            await user.SendEmailVerificationAsync();
            Debug.Log($"LoginUI: 인증 메일 전송 - {user.Email}");
            _verifyText.text = $"Mail sent to {user.Email}";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI: 인증 메일 전송 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = "Failed to send mail";
        }
    }
    
    private void SetButtonInteractable(bool isInteractable)
    {
        _signUpButton.interactable = isInteractable;
        _loginButton.interactable = isInteractable;
        _checkButton.interactable = isInteractable;
        _resendButton.interactable = isInteractable;
        _verifyLogOutButton.interactable = isInteractable;
    }
    
    // Firebase 초기화 함수
    private async Task InitFirebaseAsync()
    {
        SetButtonInteractable(false); // 버튼 잠구기
        _statusText.text = "Connecting...";

        // 의존성 체크이나 초기화라고 생각할 것.
        DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync(); 
        
        // 반환은 `DependencyStatus`가 담겨서 나올 것이므로 위에서 미리 변수로 받아둔다.
        if (status != DependencyStatus.Available)
        {
            Debug.LogError($"LoginUI: Firebase 준비 실패 - {status}");
            _statusText.text = "Firebase is not available";
            return; // 버튼 잠금 상태
        }
        
        _auth = FirebaseAuth.DefaultInstance;
        
        /*// 자동 로그인을 끄려면 Logout을 여기에
        _auth.SignOut();*/
        
        BindAuthEvents();
        _statusText.text = "";
        SetButtonInteractable(true); // 버튼 활성화 
    }
}