# PortLedger

Windows에서 이 PC의 수신 포트나 기존 점검표를 열어 포트별로 캡처 유무를 확인하고, 검토 결과를 HTML 보고서로 저장하는 데스크톱 앱입니다.

**[Windows용 ZIP 다운로드](https://github.com/patissierMongs/PortLedger/releases/latest/download/PortLedger-Windows.zip)** | [SHA-256](https://github.com/patissierMongs/PortLedger/releases/latest/download/PortLedger-Windows.zip.sha256) | [릴리스 내역](https://github.com/patissierMongs/PortLedger/releases)

![가상 점검표의 관측 상태와 캡처 연결 여부를 대조하는 항목 검토 화면](docs/images/review.png)

위 화면은 **예시 열기**로 불러온 가상 점검표입니다. 같은 `대상 001`이라도 443번과 80번 포트는 캡처가 있어 **확인**으로, 8080번 포트는 관측 상태가 미확인이고 캡처도 없어 **보류**로 표시했습니다. 나중에 보류 항목만 골라 다시 볼 수 있습니다.

## 주요 기능

| 기능 | 설명 |
|---|---|
| 이 PC 점검 | Windows에서 TCP 수신 포트와 UDP 바인딩을 읽습니다. TCP 연결 확인은 이 PC의 루프백 주소에서만 수행합니다. |
| 점검표 가져오기 | CSV의 호스트에 등장 순서대로 `대상 001`, `대상 002` 같은 번호를 붙입니다. CSV에 적힌 주소로 접속하지 않습니다. |
| 캡처 연결 | 폴더 안의 PNG 파일명을 TCP 항목의 호스트·포트와 대조해 캡처 유무를 표시합니다. |
| 항목 검토 | 여러 행을 선택해 한 번에 확인·보류·미검토로 분류합니다. 관측 상태는 그대로 유지됩니다. |
| 이어서 검토 | 검토 상태를 `.plr` 파일로 저장합니다. 다시 열 때 입력 자료가 일치하는지 확인합니다. |
| 보고서 | 전체 점검표의 검토 진행률과 상태별·프로토콜별 건수를 HTML 파일 하나로 내보냅니다. |

### 화면

| 점검 자료 준비 | 검토 보고서 |
|---|---|
| [![이 PC 점검과 CSV 불러오기, 예시 열기](docs/images/start.png)](docs/images/start.png) | [![확인 7건, 보류 2건, 미검토 3건인 검토 보고서](docs/images/report.png)](docs/images/report.png) |
| **예시 열기**를 누르면 별도 파일 없이 위의 점검표 12건을 볼 수 있습니다. | 확인 7건과 보류 2건을 합쳐 12건 중 9건을 검토했습니다. 진행률은 **75%**입니다. |

## 사용 방법

### 1. 실행

Windows 10·11과 .NET Framework 4.8 이상을 권장합니다.

1. [PortLedger-Windows.zip](https://github.com/patissierMongs/PortLedger/releases/latest/download/PortLedger-Windows.zip)을 내려받아 압축을 풉니다.
2. 폴더 안의 `PortLedger.exe`를 실행합니다. 별도 설치 과정은 없습니다.
3. **예시 열기**를 누르고 왼쪽 위 필터에서 **미검토**를 선택합니다. 남은 3건 중 한 건을 **확인**으로 바꾼 뒤 **보고서 보기**에서 진행률이 어떻게 달라지는지 확인합니다.

ZIP의 `example.html`은 처음 예시를 열었을 때의 보고서입니다. 같은 항목을 처음부터 검토하려면 **CSV 불러오기**에서 [example.csv](example.csv)를 선택하고 PNG 폴더 선택을 취소합니다. 12건 모두 미검토로 시작합니다.

### 2. 이 PC 점검

**자료 준비**에서 T3 또는 T4를 고르고 **점검 시작**을 누릅니다. TCP 연결을 기다리는 시간은 T3가 1초, T4가 0.5초입니다. 모든 인터페이스 또는 루프백에서 수신하는 TCP 포트에만 로컬 연결을 시도합니다. 이때 로컬 서비스에 접속 기록이 남을 수 있습니다.

**수신 대기**는 Windows의 수신 목록에 있지만 연결 성공까지 확인하지 못한 항목입니다. UDP는 바인딩 여부만 표시합니다.

### 3. 기존 점검표와 캡처 불러오기

**CSV 불러오기**에서 UTF-8 CSV 파일을 선택합니다. 파일 크기는 최대 64MB, 데이터는 최대 10만 행까지 지원합니다.

```csv
host,proto,port,state
alpha.example,tcp,443,open
alpha.example,tcp,8080,unknown
beta.example,udp,123,open
```

| 열 | 필수 여부 | 값 |
|---|---|---|
| `host` 또는 `호스트` | 필수 | 호스트 이름 또는 주소 |
| `port` 또는 `포트` | 필수 | 1~65535 사이의 정수 |
| `proto` 또는 `프로토콜` | 선택 | TCP 또는 UDP. 생략하면 TCP |
| `state` 또는 `상태` | 선택 | open, closed, 그 외에는 미확인 |

다음 창에서 PNG 폴더를 고르면 `alpha.example_443.png` 또는 `200_ok_alpha.example_443_https.png`가 첫 행에 연결됩니다. 선택한 폴더 바로 아래의 파일명만 확인하며, 이미지 내용을 읽거나 복사하지 않습니다. 캡처가 없으면 폴더 선택을 취소합니다.

### 4. 검토 이어가기와 보고서 저장

- **진행 저장**을 누르면 입력 자료의 SHA-256 지문과 각 행의 분류를 `.plr` 파일에 기록합니다. 같은 CSV와 캡처 연결 상태 또는 동일한 로컬 점검 결과를 연 뒤 **진행 불러오기**를 누릅니다. 진행 파일은 암호화되지 않으므로 개인 보관용으로 사용하세요.
- **HTML 보고서 저장**은 화면 필터와 관계없이 전체 항목을 집계합니다. 추가 확인 건수는 보류와 미검토를 합한 값입니다. 보고서에는 호스트 주소, 포트 번호, 계정, 이미지, 원본 경로가 들어가지 않습니다.
- PDF가 필요하면 HTML을 브라우저에서 열고 인쇄 창에서 A4와 PDF 저장을 선택합니다. 머리글과 바닥글을 끄면 파일 경로와 인쇄 날짜가 표시되지 않습니다.

## 기술 스택

| 구분 | 사용 기술 |
|---|---|
| 데스크톱 | C#, .NET Framework, Windows Forms |
| 로컬 점검 | `System.Net.NetworkInformation`, `System.Net.Sockets` |
| 저장과 출력 | CSV, SHA-256, HTML, 인쇄용 CSS |
| 빌드와 배포 | Windows C# 컴파일러, PowerShell, GitHub Actions |

## 빌드와 테스트

Windows PowerShell에서 저장소 루트를 열고 실행합니다.

| 명령 | 결과 |
|---|---|
| `.\build.cmd` | `out\PortLedger.exe` 빌드 |
| `.\build.cmd test` | 빌드 후 [자동 검사](tests/Checks.cs) 실행, 예시 보고서 생성 |
| `.\package.ps1` | 빌드와 검사 후 `dist` 폴더에 실행용 ZIP과 SHA-256 파일 생성 |

[GitHub Actions](.github/workflows/windows.yml)는 브랜치 푸시와 풀 리퀘스트에서 Windows 빌드와 검사를 실행합니다. `v1.0.0` 형식의 태그를 푸시하거나, **Run workflow**에서 `main` 브랜치와 릴리스 버전을 지정하면 검사를 통과한 ZIP과 체크섬을 GitHub Releases에 게시합니다. 버전을 비워 두면 빌드와 검사만 실행합니다.
