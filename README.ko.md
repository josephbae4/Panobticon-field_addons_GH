# PANOBTICON FIELD

> 감시의 구조적 비대칭 — *보지 않으면서 보는 것, 보이면서 되볼 수 없는 것* — 을 계산 가능한 3D 장(field)으로 정량화하는 Rhino / Grasshopper 플러그인.

벤담의 판옵티콘(1791)과 푸코의 해석이 개념적 기반이다. 공학적 기여는 네이티브 C++ BVH 레이캐스터로 연산되고, 시간과 관찰자 집합에 걸쳐 누적되며, 인식-불확실성 모델로 심리적 압박으로 분해되는 복셀 기반 **가시성 장**이다.

---

## 개념적 토대

Isovist, VGA 등 기존 가시성 도구는 가시성을 대칭 관계로 정의한다: p가 q를 보면 q도 수학적으로 p를 본다. 이 대칭성이 바로 판옵티콘의 비대칭 — 감시자는 보이지 않으면서 보고, 수감자는 볼 수 없으면서 보인다 — 을 표현할 수 없는 구조적 한계다.

Panobticon Field는 두 방향화된 양을 분리해 이 문제를 해결한다:

```
E(x) — Exposure(노출):  관찰자 → 점   (관찰자 집합에게 x가 얼마나 보이는가)
G(x) — Gaze(시선):      점 → 관찰자   (x가 관찰자를 얼마나 되볼 수 있는가)
A(x) = E(x) − G(x)    — Asymmetry(비대칭)
```

`A(x) > 0` : 판옵티콘적 위치 — 보이지만 되볼 수 없음  
`A(x) < 0` : 감시자적 위치 — 보지만 보이지 않음  
`A(x) = 0` : 대칭 — 일반적인 개방 공간

---

## V2 → V3 전환

V2는 이 양들을 **점 대 점 스칼라 관계**로 계산했다. 한 위치의 비대칭을 표현하기에는 충분했지만, **겹치는 영역으로서의 감시** — CCTV는 점이 아닌 영역을 커버하고, 여러 카메라의 커버리지가 시간에 따라 중첩되며, 그 중첩의 밀도 자체가 감시 구조 — 를 표현할 수 없었다.

V3는 계산 대상 자체를 재정의한다:

```
V2: 점 p와 관찰자 o 사이의 스칼라 관계
V3: 가시성 장  V(x, t) : R³ × time → [0, 1]
    여기서 V(x, t) = 시각 t에 x를 볼 수 있는 관찰자의 비율
```

나머지는 이 재정의에서 파생된다.

---

## 아키텍처

```
Grasshopper (.gha)
  └─ Panobticon.Components (C#)   — 얇은 GH_Component 래퍼 + 시각화
       ├─ Panobticon.Core (C#)    — V2 엔진 (Exposure / Gaze / Asymmetry)
       └─ PanobticonCore.dll (C++) — V3 복셀 장 연산 엔진
            ├─ BVH (Slab AABB + Möller–Trumbore 삼각형 교차)
            ├─ ComputeVisibilityField  — 단일 스냅샷 복셀 장, OpenMP 병렬
            ├─ ComputeTemporalField   — 다단계 누적, OpenMP 병렬
            ├─ TraceRays              — Line 모드 레이트레이싱
            └─ ComputeIsovist2D / ComputeIsovistAreas  — 2D Isovist 베이스라인
```

C# 컴포넌트는 P/Invoke로 네이티브 DLL을 **배치(씬 전체) 단위 호출** — 관찰자 집합과 장애물 기하 전체를 연산당 한 번만 마샬링한다. 도시 규모 복셀 그리드를 실시간에 가깝게 처리하는 이유다.

---

## 컴포넌트

### 0_Agents — 관찰자와 피감시자 정의

| 컴포넌트 | 설명 |
|---|---|
| Observer Agent | 카메라/경비원: 위치, 방향, FOV, 사거리, 대기 감쇠 → `BR_GazeData` |
| Subject Agent | 평가 포인트: 심리적 민감도(η), 행동 유형 |
| CCTV Loader | CSV / GeoJSON에서 카메라 위치 로드 (서울 EPSG:5186 내장) |
| Building Loader | GeoJSON에서 건물 기하 로드 |
| Panobticon Settings | 6개 공통 물리 파라미터를 Goo 하나로 묶음 |

### 1_Field — V2 방향 시선 장

| 컴포넌트 | 설명 |
|---|---|
| Exposure | E(p): 각 점을 볼 수 있는 관찰자의 비율 |
| Gaze | G(p): 각 점이 관찰자를 얼마나 되볼 수 있는가 (탭: Geometric / Cognitive / Blend) |
| Dynamic Exposure / Gaze | 순찰 경로 샘플링을 포함한 시계열 버전 |
| Power Analyst | 핵심 엔진: 관찰자 기하로부터 심리적 압박 P 계산 |
| Temporal Sim | 순찰 경로를 따라 시간 평균 노출 계산 |

### 2_Formation — 비대칭 장

| 컴포넌트 | 설명 |
|---|---|
| Asymmetry | A(x) = E(x) − G(x), 정적 |
| Dynamic Asymmetry | A(x, t), 시간 해상 |

### 3_Display — 시각화

| 컴포넌트 | 설명 |
|---|---|
| Display Conductor | 통합 컬러라이저: Gradient / Bipolar / Grade; 통계 + 히스토그램 HUD |
| Graph Reporter | 평균, 분산, Gini, 커버리지%, 피트니스 스코어 |
| Report Exporter | CSV 내보내기 |

### 4_Metrics — 베이스라인 및 상관관계

| 컴포넌트 | 설명 |
|---|---|
| Baseline Isovist | 포인트별 2D isovist 면적 |
| Baseline VGA | VGA 시각 연결성 및 정규화 통합도 |
| Correlation Report | 두 장 계열 간 Pearson r |
| Metrics Export | 포인트별 CSV |

### 5_Audit — 보안 감사

| 컴포넌트 | 설명 |
|---|---|
| Vulnerability Grade | 사각지대 4등급 분류 |
| Dead Zone Finder | 감시 공백의 공간 클러스터링 |
| Placement Optimizer | 신규 카메라 추천 위치 |

### 6_Field3D — V3 복셀 가시성 장 *(V3 신규)*

| 컴포넌트 | 설명 |
|---|---|
| **Visibility Field** | 4가지 모드 복셀 장 (탭 전환): **Point** 이산 샘플, **Line** 레이트레이싱, **Surface** Isovist 폴리곤, **Volume** 3D 복셀 메시. 입력: Observers, Obstacles, Origin, CellSize, N, MaxRange, RayCount, Threshold, LodFactor, **Directions**, **FovDeg** |
| **Temporal Overlay** | 시간축 V(x,t) 누적: **Union**(max), **Intersect**(min), **Sum**, **Product**(×). PatrolPath는 곡선 접선을 시선 방향으로 자동 사용. LongestBlind 출력 |
| **Subject Pressure** | P(x) = E_field(x) × Aw(x) × U(x). Aw: 인식 계수 (탭: Geometric / Cognitive / Contextual). U: 불확실성 증폭기 = 1 + λ · σ_t[V(x,t)] |
| **Disparity Field** | Δ(x) = E_field(x) − P(x). Δ > 0: 무방비 지대 (노출되지만 압박 없음). Δ < 0: 과잉 규율 지대 (푸코의 내면화된 규율을 수치로) |
| **Field Validation** | V3 장과 고전 Isovist 베이스라인 간 Pearson r 검증 |

---

## Visibility Field 4가지 모드

| 모드 | 답하는 질문 | 출력 |
|---|---|---|
| Point | 어디가 감시 밀도가 높은가? | 복셀 중심점 + 가시성 [0,1] |
| Line | 각 레이가 어디서 막히는가? | 레이 선분 + 히트 포인트 |
| Surface | 각 관찰자의 커버리지 면적은? | Isovist 폴리곤 메시 |
| Volume | 3D 감시 외피는 어디까지인가? | 복셀 박스 메시 |

---

## 시간적 중첩

`C06_TemporalOverlay`는 스냅샷 시퀀스 V(x, t)를 누적한다:

```
Union     V∪(x) = max_t V(x,t)          — 한 번이라도 보이는 커버리지
Intersect V∩(x) = min_t V(x,t)          — 항상 보이는 영역 (지속 감시)
Sum       VΣ(x) = Σ_t V(x,t)            — 누적 노출 (1 초과 가능)
Product   V×(x) = Π_t(1 + V(x,t)) − 1  — 강도 곱셈 증폭
```

`LongestBlind(x)` — x가 연속으로 안 보인 가장 긴 스텝 수 — 는 별도 장으로 출력된다. 이것이 "언제 보일지 모른다"는 불확실성의 공간적 구현이다: LongestBlind가 높은 복셀이 피감시자가 가장 오래 행동할 수 있는 시공간적 사각지대다.

---

## 주체 압박 모델

판옵티콘을 단순히 "보인다 = 압박받는다"로 읽으면 정보 비대칭의 핵심이 빠진다. Panobticon Field는 이를 세 항으로 분해한다:

```
P(x) = E_field(x) × Aw(x) × U(x)

Aw(x) — 인식 계수 (주체가 감시자/카메라를 얼마나 인식하는가)
  Geometric:   광학적 인식 (차폐 고려)
  Cognitive:   거리 기반 인지 감쇠 (차폐 무시 — "느낌으로 안다")
  Contextual:  CPTED 자연감시 이론: 열린공간 × 1.0 / 창문 뒤 × 0.6 /
               벽 뒤 × 0.2 / 반사면 × 1.3

U(x) — 불확실성 증폭기
  U = 1 + λ · σ_t[V(x,t)]
  가시성의 시간적 변동이 클수록 → 언제 보일지 모를수록 → 압박 증폭
```

`DisparityField`의 출력 `Δ(x) = E_field(x) − P(x)`:
- `Δ > 0` : 실제로 보이지만 압박을 못 느끼는 **무방비 지대**
- `Δ < 0` : 실제로 안 보이지만 압박을 느끼는 **과잉 규율 지대** (푸코의 규율 내면화를 수치로 표현)

---

## FOV 콘 — 방향성 관찰자

V3의 각 관찰자는 위치 `(x, y, z)` 외에 시선 방향 `(dx, dy, dz)`를 가진다. 복셀은 레이 캐스팅 전에 FOV 콘으로 걸러진다:

```
cosAngle = dot(normalize(voxel − obs), normalize(obsDir))
cosAngle < cos(fovDeg / 2) → 스킵 (콘 밖)
```

`(dx, dy, dz) = (0, 0, 0)` 또는 `FovDeg = 360` 으로 설정하면 전방위 동작(이전 버전 호환). `C06_TemporalOverlay`에서 PatrolPath를 사용하면 각 샘플 지점의 곡선 접선이 자동으로 시선 방향으로 사용된다.

---

## 요구 사항

| | |
|---|---|
| Rhino | 8 SR1 이상 |
| Grasshopper | Rhino 8 번들 |
| .NET | Framework 4.8 |
| Visual C++ 런타임 | VS2022 재배포 패키지 (PanobticonCore.dll 필요) |
| Visual Studio | 2022 (소스 빌드 시) |

---

## 설치

### 소스에서 빌드

```
git clone https://github.com/josephbae4/Panobticon-field_addons_GH.git
```

1. Visual Studio 2022에서 `Panobticon.sln` 열기.
2. 구성을 **Release | x64**로 설정.
3. 솔루션 빌드 (`Ctrl+Shift+B`). 다음이 빌드된다:
   - `PanobticonCore.dll` — C++ 네이티브 엔진 (`cpp/PanobticonCore/PanobticonCore.vcxproj` 필요)
   - `Panobticon.Components.gha` — Grasshopper 플러그인
   - `Panobticon.Core.dll` — 공유 C# 엔진
4. 다음 세 파일을 Grasshopper Libraries 폴더에 복사:
   ```
   cpp/PanobticonCore/bin/PanobticonCore.dll
   src/Panobticon.Components/bin/Release/Panobticon.Components.gha
   src/Panobticon.Components/bin/Release/Panobticon.Core.dll
   ```
   > Grasshopper Libraries 위치: Grasshopper에서  
   > `File → Special Folders → Components Folder`  
   > (보통 `%AppData%\Grasshopper\Libraries\`)
5. 각 파일 우클릭 → **속성 → 차단 해제**.
6. Rhino를 완전히 닫고 다시 실행.

Grasshopper에 **PANOBTICON FIELD** 탭이 나타난다.

---

## 검증

C++ 엔진에는 독립 실행 sanity 테스트 하니스가 포함된다:

```
dotnet run --project cpp/PanobticonCore/test_cs/PInvokeTest.csproj
```

기대 결과: `=== Results: 57 passed, 0 failed ===`

57개 테스트는 다음을 검증한다: Ping, 차폐 정확성, 다중 관찰자 평균, 시간적 누적(Union / Intersect / Sum / LongestBlind), 순수 수학 계측값(Pressure, Asymmetry, LOD, Pearson r), FOV 콘 3가지(방향 필터링, 360° 복귀, 방향 미지정 하위호환).

---

## 프로젝트 구조

```
Panobticon-field_addons_GH/
├── Panobticon.sln
├── README.md           (영어)
├── README.ko.md        (한국어)
├── cpp/
│   └── PanobticonCore/          — C++ 네이티브 엔진
│       ├── PanobticonCore.vcxproj
│       ├── include/
│       │   ├── BVH.h            — Slab AABB + Möller–Trumbore BVH
│       │   └── Exports.h        — 공개 C API (extern "C")
│       ├── src/
│       │   └── Exports.cpp      — ComputeVisibilityField / TemporalField 등
│       └── test_cs/
│           └── Program.cs       — 57개 P/Invoke sanity 테스트
└── src/
    ├── Panobticon.Core/          — 공유 C# 엔진 (V2 Exposure/Gaze/Asymmetry)
    └── Panobticon.Components/    — Grasshopper 플러그인
        ├── Bridge/
        │   └── PanobticonCoreBridge.cs   — P/Invoke 래퍼
        ├── Field3D/              — V3 컴포넌트 (C06_*)
        ├── Agents/               — C00_*
        ├── Field/                — C01_*
        ├── Asymmetry/            — C02_*
        ├── Display/              — C03_*
        └── Metrics/              — C04_*
```

---

## AI 사용 공시

이 프로젝트는 코드 생성 및 문서화에 생성형 AI(Anthropic Claude)를 활용했다. 연구 설계, 검증 실행, 지적 주장에 대한 책임은 저자에게 있다.

---

## 라이선스

MIT License — Copyright (c) 2026 josephbae4
