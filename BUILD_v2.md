# Panobticon Field v2.0 — 빌드 가이드

이 트리는 기존 v1 전체 + 비대칭 엔진(Exposure/Gaze/Asymmetry)이 통합된 완성본입니다.

## 빌드
SDK-style 프로젝트라 새 파일이 자동 포함됩니다. csproj 수정 불필요.

1. `src/Panobticon.sln` (또는 폴더)을 Visual Studio / `dotnet build`로 열기
2. Build → `Panobticon.Components.gha` 생성
3. .gha를 Grasshopper Libraries 폴더에 복사
   (Rhino > Grasshopper > File > Special Folders > Components Folder)
4. Rhino 재시작

## dotnet CLI로 빌드 시
```
cd src
dotnet build Panobticon.Components/Panobticon.Components.csproj -c Release
```
(RhinoCommon / Grasshopper 참조가 NuGet으로 걸려 있어야 함 — 기존 v1과 동일 환경)

## 신규 컴포넌트 (PANOBTICON FIELD 탭)
- 1_Field → **Exposure**, **Gaze** (좌클릭 [Geo][Cog][Blend] 탭)
- 2_Formation → **Asymmetry**

## 남은 작업
- 신규 3개 컴포넌트 아이콘: 현재 `Icon => null`. PNG 임베딩 + `IconLoader.Get("...")` 연결.
- (선택) AsymUtil 차폐를 기존 BR_OcclusionLogic으로 통일 (옵션 2 리팩터링).

## 차폐 로직 현재 상태 (옵션 1)
AsymUtil이 자체 binary 차폐(Brep/Mesh 교차) 사용. 독립적이라 바로 컴파일됨.
정교화하려면 BR_OcclusionLogic.GetVisibilityFactor(LOD/kappa 지원) 호출로 교체 가능.
