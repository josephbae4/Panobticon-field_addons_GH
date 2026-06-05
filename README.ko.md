# PANOBTICON FIELD

> 감시를 연속적인 **시선 노출장(gaze-exposure field)** 으로 모델링하고, 생성적 공간 형태 변형을 구동하는 Rhino 8 / Grasshopper 플러그인.

푸코의 파놉티시즘은 개념적 동기다. 이 프로젝트의 공학적 기여는 **(a) 관찰자 기하로부터 심리적 압박을 계산하고, (b) 1D / 2D / 3D 형태 생성을 구동하며, (c) 고전적 가시성 측정(isovist, viewshed, VGA)에 대해 검증된** 단위 불변 물리 기반 시선장이다.

---

## 무엇을 하는가

이 플러그인은 *누가 어디를, 얼마나 강하게 볼 수 있는가*를 공간 격자 위의 스칼라 압박 필드로 변환한다. 압박이 높은 구역은 감시 노출이 극대화된 지점이고, 낮은 구역은 공간적 은신처다. 그 필드는 세 종류의 생성적 형태를 구동한다:

- **Flow Tectonics** — 필드를 따라가는 도피 경로 스트림라인
- **Surface Morph** — 버텍스 법선 방향 메시 변형
- **Volume Modulator** — 압박이 임계값을 초과하는 복셀 침식

별도의 **Metrics / Validation** 패널에서 필드를 isovist 면적, viewshed 카운트, VGA 연결성과 비교할 수 있어 정량적 설계 연구에 활용할 수 있다.

---

## 요구 사항

| | |
|---|---|
| Rhino | 8 SR1 이상 |
| Grasshopper | Rhino 8 번들 |
| Visual Studio | 2022 (소스 빌드 시) |
| .NET | Framework 4.8 |

---

## 설치

### 소스에서 빌드

```
git clone https://github.com/josephbae4/PanobticonField.git
```

1. **Visual Studio 2022**에서 `Panobticon.sln`을 열기.
2. NuGet 패키지 복원 (`솔루션 우클릭 → NuGet 패키지 복원`).
3. `Panobticon.Components` 프로젝트 빌드 (Debug 또는 Release).
4. 빌드 출력 폴더로 이동:
   ```
   src/Panobticon.Components/bin/Debug/net48/
   ```
5. **두 파일 모두** Grasshopper Libraries 폴더에 복사:
   ```
   Panobticon.Components.gha
   Panobticon.Core.dll
   ```
   > Grasshopper Libraries 폴더 위치: Grasshopper에서  
   > `File → Special Folders → Components Folder`  
   > (보통 `%AppData%\Grasshopper\Libraries\`)

6. 각 파일 우클릭 → **속성 → 차단 해제** (Windows 보안).
7. Rhino를 완전히 닫고 다시 실행.

Grasshopper에 **PANOBTICON FIELD** 탭이 나타난다.

> `RhinoCommon.dll`과 `Grasshopper.dll`은 복사하지 않아도 된다 — Rhino에 이미 포함되어 있다.

---

## Grasshopper 컴포넌트

### 0_Agents — 관찰자와 피감시자 정의

| 컴포넌트 | 닉네임 | 설명 |
|---|---|---|
| Observer Agent | `Obs-Agent` | 카메라/경비원의 위치, 시선 방향, FOV, 사거리, 대기 감쇠를 `BR_GazeData` 객체로 패킹 |
| Subject Agent | `Sub-Agent` | 평가 포인트에 심리적 민감도(Eta)와 행동 유형(Static / Dynamic / Target) 부여 |

### 1_Field — 감시 필드 계산

| 컴포넌트 | 닉네임 | 설명 |
|---|---|---|
| Spatial Probe | `S-Probe` | Brep 표면에 수직 레이를 쏴 분석용 점격자 생성 |
| Power Analyst | `P-Analyst` | **핵심 엔진 노드.** 병렬 필드 솔버 실행; 정규화된 압박(0~1)과 행동 보정 결과 벡터 출력 |
| Temporal Sim | `T-Sim` | 순찰 경로를 따라 이동하는 관찰자를 N 타임 스텝으로 샘플링해 시간 평균 노출 계산 |

### 2_Formation — 필드에서 형태 생성

| 컴포넌트 | 닉네임 | 설명 |
|---|---|---|
| Flow Tectonics | `Flow-T` | 시드 포인트에서 벡터 필드를 따라 Euler 적분으로 도피 경로 생성; 직교 모드 지원 |
| Surface Morph | `Surf-M` | 탈출 벡터와 버텍스 법선의 내적으로 메시 버텍스를 법선 방향으로 변위 |
| Volume Modulator | `Vol-M` | Brep 볼륨을 복셀화하고 압박이 임계값을 초과하는 복셀 침식 |
| Fitness Bridge | `F-Bridge` | `|평균 노출 − 목표값|`을 단일 페널티로 압축해 Galapagos / Wallacei 최적화 루프에 연결 |

### 3_Display — 시각화

| 컴포넌트 | 닉네임 | 설명 |
|---|---|---|
| Visual Flow | `V-Flow` | 벡터 선을 그리고 압박값을 파란색 → 빨간색 그라디언트로 색상 매핑 |
| Graph Reporter | `G-Report` | 평균, 분산, Gini, 커버리지%, 노출/은신 구역 점 리스트, 분산 매칭 피트니스 스코어 출력 |

### 4_Metrics — 검증 및 내보내기

| 컴포넌트 | 닉네임 | 설명 |
|---|---|---|
| Metrics Export | `M-Export` | 평균, 분산, Gini, 커버리지 계산 및 선택적 포인트별 CSV 파일 출력 |
| Baseline Isovist | `B-Isovist` | 2D isovist 면적(방사형 레이 팬)과 포인트별 이진 viewshed 카운트 계산 |
| Baseline VGA | `B-VGA` | VGA 스타일 시각 연결성 및 정규화된 통합도 계산 (O(n²); 2000점 초과 시 경고) |
| Correlation Report | `Corr` | 시선장과 임의 베이스라인 계열 간 Pearson r 및 r² 계산 |

---

## 기본 워크플로

```
[포인트 리스트]  ──→  Observer Agent ──┐
                                       ├──→  Power Analyst ──→  Visual Flow
[포인트 리스트]  ──→  Subject Agent  ──┘      │
        ↑                                     ├──→  Flow Tectonics
   Spatial Probe                              ├──→  Surface Morph
   (Brep 자동 격자화)                          ├──→  Volume Modulator
                                              ├──→  Graph Reporter
                                              └──→  Metrics Export  →  CSV
```

---

## 물리 모델

### 한 점에서의 시선 강도

관찰자 *o*, 평가 포인트 *p*, 거리 *d*에 대해:

```
d_eff    = d / MaxDistance                      (무차원 — 단위 불변)
I        = Power · exp(−β · d_eff) / (d_eff² + ε)
```

`MaxDistance` 밖이거나 FOV 콘 밖의 포인트는 강도 0을 반환한다.  
`β`는 대기 감쇠, `ε`는 특이점 방지 상수다.

### 심리적 압박

```
force    = Σ_o  I_o · vis_o
pressure = 1 / (1 + exp(−(k · force + η)))      k = SigmoidGain, η = Tolerance
```

`k`는 필드 대비를 조절하고 0~1 매핑을 절대적 모델 스케일에서 분리한다.  
force가 0일 때(관찰자 없음) pressure는 강제로 0이 된다.

### 차폐(Occlusion)

- **Binary** (기본): 첫 장애물 충돌 → 가시성 = 0
- **High-res**: `가시성 = κ^h` (h = 레이어 충돌 횟수, κ = 투과율)

### 행동 유형

| 유형 | 정수값 | 결과 벡터 |
|---|---|---|
| Static | 0 | 제로 벡터 (이동 없음) |
| Dynamic | 1 | 관찰자에서 멀어지는 방향 (도피) |
| Target | 2 | 관찰자 쪽으로 향하는 방향 (유인) |

---

## 헤드리스 검증 하니스

`Panobticon.Validation`은 **Rhino UI 없이** 실험을 실행해 논문 표와 그래프용 CSV 데이터를 생성하는 독립 콘솔 프로그램이다.

### 빌드

Visual Studio에서 `Panobticon.Validation` 프로젝트를 빌드한다.  
기본 경로(`C:\Program Files\Rhino 8\System\`)에 Rhino 8이 설치되어 있어야 한다.

### 실행

```
Panobticon.Validation.exe [모드] [출력-디렉토리]
```

| 모드 | 실행 내용 |
|---|---|
| `sensitivity` | β, gain, FOV, 격자 해상도 스윕 → 안정성 및 수렴 곡선 |
| `groundtruth` | 해석적으로 알려진 커버리지 대비 모델 복원 정확도 측정 |
| `performance` | 문제 크기별 직렬 vs 병렬 런타임 벤치마크 |
| `all` | 세 실험 순차 실행 |

**예시:**
```
Panobticon.Validation.exe all C:\results\
```

출력 폴더에 `sensitivity.csv`, `groundtruth.csv`, `performance.csv`가 저장된다.  
콘솔에 진행 상황이 출력되며, Rhino UI 창은 열리지 않는다.

---

## 단위 테스트 실행

```
dotnet test
```

또는 Visual Studio의 **테스트 탐색기**를 사용한다. 주요 테스트:

- `Field_IsScaleInvariant_WhenNormalized` — 기하를 ×1000 스케일해도 강도 비율 보존
- `FieldSolverTests.Serial_Equals_Parallel` — 병렬화가 결과를 바꾸지 않음
- `StatisticalMetricsTests` — 평균, 분산, Gini, Pearson r

---

## 프로젝트 구조

```
PanobticonField/
├── Panobticon.sln
├── README.md              (영어)
├── README.ko.md           (한국어)
├── docs/
│   ├── METHOD.md            물리 및 검증 명세
│   └── REPRODUCIBILITY.md   실험 재현 절차
└── src/
    ├── Panobticon.Core/
    │   ├── Config/          BR_SimulationSettings
    │   ├── Data/            BR_GazeData, BR_SubjectData, BR_FieldSample
    │   ├── Engine/          BR_PhysicsEngine, BR_OcclusionLogic,
    │   │                    BR_FieldSolver, BR_TemporalIntegrator
    │   └── Analysis/        BR_StatisticalMetrics, BR_IsovistBaseline,
    │                        BR_VisibilityGraph, BR_GroundTruth
    ├── Panobticon.Components/
    │   ├── Agents/          C00_*
    │   ├── Field/           C01_*
    │   ├── Formation/       C02_*
    │   ├── Display/         C03_*
    │   └── Metrics/         C04_*
    ├── Panobticon.Validation/
    │   ├── Program.cs
    │   ├── ValidationHarness.cs
    │   ├── Experiment_Sensitivity.cs
    │   ├── Experiment_GroundTruth.cs
    │   └── Experiment_Performance.cs
    └── Panobticon.Tests/
        ├── PhysicsEngineTests.cs
        ├── OcclusionLogicTests.cs
        ├── StatisticalMetricsTests.cs
        └── FieldSolverTests.cs
```

---

## 핵심 설계 결정

**스케일 불변성.** 감쇠 전에 거리를 `MaxDistance`로 나눠 강도를 무차원으로 만든다. 모델이 밀리미터로 작성되든 미터로 작성되든 결과가 동일하다.

**단일 구현.** 모든 관찰자 × 포인트 루프는 `BR_FieldSolver`를 통해 실행되며, 이는 Grasshopper 컴포넌트, 단위 테스트, 검증 하니스가 공유한다. 중복 계산 경로가 없다.

**엔진과 UI 분리.** `Panobticon.Core`는 Grasshopper 타입에 의존하지 않는다. GH 컴포넌트는 `GH_ObjectWrapper` 입력을 언래핑하고 Core에 위임하는 얇은 래퍼다.

**재현 가능성.** 모든 상수(epsilon, sigmoid gain, occlusion tolerance, RNG seed)는 `BR_SimulationSettings`에 집중되어 있다. 설정 인스턴스를 고정하면 모든 실행이 결정론적이다.

---

## AI 사용 공시

이 프로젝트는 코드 생성 및 문서화에 생성형 AI 도구(Anthropic Claude)를 활용했다. 연구 설계, 검증 실행 및 지적 주장에 대한 책임은 저자에게 있다.

---

## 라이선스

MIT License

Copyright (c) 2026 josephbae4

이 소프트웨어 및 관련 문서 파일("소프트웨어")의 복사본을 취득한 모든 사람에게 소프트웨어를 제한 없이 사용, 복사, 수정, 병합, 게시, 배포, 재라이선스 부여 및 판매할 수 있는 권한을 무료로 부여하며, 다음 조건에 따라 소프트웨어를 제공받는 사람도 동일한 권한을 갖는다:

위의 저작권 표시 및 이 허가 표시는 소프트웨어의 모든 복사본 또는 실질적인 부분에 포함되어야 한다.

소프트웨어는 상품성, 특정 목적에의 적합성 및 비침해에 대한 보증을 포함하되 이에 국한되지 않는 어떠한 종류의 명시적 또는 묵시적 보증 없이 "있는 그대로" 제공된다. 저자 또는 저작권자는 계약, 불법 행위 또는 기타 이유로 인한 소프트웨어 또는 소프트웨어의 사용 또는 기타 거래로 인해 발생하는 청구, 손해 또는 기타 책임에 대해 어떠한 경우에도 책임을 지지 않는다.
