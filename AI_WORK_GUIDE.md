# AI_WORK_GUIDE.md — Bulk Recipe Generator (Lilly Edition)

> 작업 전 [메인 README](README.md)와 [RimWorldModBase 공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)을 읽는다. 이어서 현재 작업에 해당하는 공통 SKILL.md를 실제로 연다.

## 1. 프로젝트 정보

- 모드 이름: Bulk Recipe Generator (Lilly Edition)
- PackageId: lilly.bulkrecipegenerator
- AssemblyName: Ad2mod
- RootNamespace: Ad2mod
- Harmony ID: com.local.anon.ad2 (기존 ID 유지)
- GitHub: https://github.com/RimWorldLilly/BulkRecipeGenerator
- 기본 브랜치: main
- 대상 게임: RimWorld 1.7 전용
- 빌드 도구: .NET SDK 10
- 의존성: Harmony 3.0, VersionFromManifest NuGet 패키지
- 원본: Lowlofir, 후속 작업: Mlie
- 현재 작업 범위: 전역 배율에서 프리셋별 배율·제작대·레시피 대상으로 전환

## 2. 실제 프로젝트 구조

| 경로 | 역할 |
|---|---|
| Source/Ad2mod/Ad2mod.csproj | .NET 10 프로젝트, RimWorld 1.7 및 Harmony 참조 |
| Source/Ad2mod/Ad2.cs | 배율 레시피 Def 생성, 원본/생성 레시피 관계, 생성 대상 제작대 추적 |
| Source/Ad2mod/BulkRecipeBillTracker.cs | 복제된 작업 계획과 원본 Bill의 관계를 GameComponent 저장 데이터로 추적 |
| Source/Ad2mod/Ad2Mod.cs | 전역 옵션 및 프리셋 관리 Mod Options UI |
| Source/Ad2mod/Ad2Settings.cs | 설정 직렬화, 구버전 설정 마이그레이션, 프리셋 적용 대상 판정 |
| Source/Ad2mod/BulkRecipePreset.cs | 프리셋 데이터, Scribe 직렬화 및 기존 레시피·제작대 범위 복원 |
| Source/Ad2mod/DefIdentity.cs | packageId + defName 기반 Def 안정 키 |
| Source/Ad2mod/DefSelectionWindow.cs | 프리셋별 제작대·레시피 선택 UI |
| Source/Ad2mod/HarmonyPatches/ThingDef_AllRecipes.cs | 제작대별 생성 레시피 노출 필터 |
| Source/Ad2mod/HarmonyPatches/FloatMenuOption_DoGUI.cs | 원본 레시피 우클릭 메뉴의 제작대 대상 필터 |
| Source/Ad2mod/HarmonyPatches/ | 기존 BillStack 및 FloatMenu 상호작용 패치 |
| 1.7/Defs/Things_Misc.xml | 생성 레시피의 미완성 아이템 Def |
| 1.7/Assemblies/Ad2mod.dll | 게임에 배포되는 모드 어셈블리 |
| Build.bat | 저장소 루트의 로컬 Release 빌드 |
| .github/workflows/build.yml | Windows/.NET 10 Release CI 및 생성 DLL 반영 |
| Languages/*/Keyed/Strings.xml | 다국어 옵션·선택 창 문자열 |
| About/About.xml | PackageId, 1.7 지원 및 모드 메타데이터 |
| Textures/Lilly_64.png | Mod Options 아이콘 |

## 3. 사용자 확정 기능 및 대상 규칙

- 배율 목록과 활성 배율은 프리셋별로 독립 저장한다.
- 프리셋마다 레시피 범위를 `모든 적격 레시피` 또는 `선택한 레시피만`으로 명시한다. 새 프리셋은 선택 레시피 전용이며, 선택 항목이 비어 있으면 생성하지 않는다.
- `allRecipes` 및 `recipeScopeInitialized`는 레시피 범위를 저장한다. 기존 저장값은 `recipeDefNames`가 비어 있으면 전체 레시피, 비어 있지 않으면 선택 레시피 모드로 한 번만 복원한다.
- 프리셋마다 제작대도 독립 선택한다. 새 프리셋은 모든 호환 제작대를 기본값으로 사용하며, 선택 제작대 전용으로 전환 후 선택 목록이 비어 있으면 생성하지 않는다. `restrictToSelectedWorkbenches`는 이 명시적 빈 선택 상태를 저장한다.
- 모든 제작대 적용 체크박스를 제공한다.
- Mod Options 전역 설정 영역은 동일한 너비의 3열로 나눈다: 일반 설정, 레시피 생성 설정, 레시피 관리. 모든 체크박스는 체크 표시를 왼쪽, 항목명을 오른쪽에 배치하며, 기본 `Widgets.CheckboxLabeled`의 오른쪽 체크박스 배치를 그대로 사용하지 않는다. 체크박스와 라벨 모두 클릭 가능하게 유지하고 기존 툴팁을 보존한다. 작업량 입력/적용은 한 줄, 레시피 관리 버튼은 관리 열의 동일한 너비로 정렬한다.
- 활성 프리셋의 대상 판정:
  - `allRecipes=true`이면 모든 적격 레시피, `false`이면 `recipeDefNames`에 저장된 레시피만 대상이며, 선택 목록이 비어 있으면 미적용한다.
  - `allWorkbenches=true`이면 해당 레시피를 사용할 수 있는 모든 제작대, `false`이면 `workbenchDefNames`에 저장된 제작대만 대상이며, 선택 목록이 비어 있으면 미적용한다.
  - 레시피와 제작대를 모두 선택 범위로 지정하면 두 조건의 교집합(AND)만 생성한다.
  - 같은 레시피와 배율을 여러 프리셋이 요청하면 대상 제작대 집합을 합쳐 변형 Def를 하나만 생성한다.
- 모든 제작대 적용이 켜져 있으면 개별 제작대 선택은 무시한다. 기존 프리셋은 레시피·제작대 선택 목록을 이용해 이전 동작을 보존한다. 제작대가 비어 있고 레시피가 지정되어 있던 기존 프리셋은 모든 제작대로 정규화한다.
- 동일 원본 레시피와 동일 배율을 여러 프리셋이 요청하면 제작대 집합을 합쳐 하나의 생성 Def만 만든다.
- Mod Options 상세 순서는 이름/활성화 → 레시피 범위와 선택 레시피 미리보기 → 제작대 범위와 선택 제작대 → 생성 배율이다. 프리셋 목록에는 활성 상태와 레시피 범위를 표시한다.
- 선택 레시피 미리보기는 선택 키가 바뀔 때만 다시 계산한다.
- 제작대 선택창은 모드 목록 + 제작대 목록의 2열이다. 후보 ThingDef는 `ThingDef.IsWorkTable == true`이고 `AllRecipes`가 하나 이상인 경우만 포함한다. `IsWorkTable`은 `thingClass`가 `Building_WorkTable`을 상속하는지 판정한다. 이전 버전에서 저장된 비제작대 선택 키는 선택창을 열 때 제거한다.
- 레시피/제작대 선택창 모두 검색, 모드 필터, (레시피 창은 카테고리 필터), 전체/선택됨/선택 안 됨 필터 결과를 대상으로 `보이는 항목 전체 선택`과 `보이는 항목 선택 해제`를 제공한다. 버튼은 `BuildVisibleGroups()` 결과에만 적용하고 숨겨진 항목이나 다른 모드의 Def를 변경하지 않는다.
- `RecipeDef.AllRecipeUsers`를 실제 생성 대상으로 사용할 때도 `IsWorkTable`인 ThingDef만 남긴다.
- 레시피 선택창은 모드 목록 + 생산물 카테고리 목록 + 레시피 목록의 3열이다.
- 레시피 선택 후보는 `Ad2.IsEligibleSourceRecipe()`로 통일한다. `RecipeDef.IsSurgery`인 수술·치료 대상 레시피는 제외한다. 재료가 1개 이상이고 `ProducedThingDef`가 존재하는 실제 생산 레시피여야 하며, `AllRecipeUsers` 중 실제 `IsWorkTable`인 제작대가 하나 이상 있어야 한다. 품질 제품 제한과 원본 작업량 제한도 실제 생성 설정과 동일하게 적용한다. `BuildGroups()`와 `BuildCategories()`는 이 후보만 표시하고, 선택창 생성 시 저장된 부적격 레시피 키도 정리한다.
- 모드/카테고리 필터 목록은 현재 적용 중인 항목에 `▶` 표식과 선택 강조 배경을 표시한다. 기본 `전체` 항목도 현재 선택 상태로 표시한다.
- 카테고리 UI는 자체 버튼 트리를 만들지 않는다. 기본 ThingCategoryNodeDatabase.RootNode와 TreeNode_ThingCategory를 유지하고 Listing_Tree의 OpenCloseWidget, LabelLeft, EndLine을 이용해 게임 기본 계단식 목록 형태로 표시한다. 확장 상태에는 별도 단일 비트 마스크를 사용해 다른 필터 UI의 펼침 상태와 분리한다.
- 모드 목록은 버튼 스타일 대신 일반 텍스트 행과 선택 강조를 사용한다. 모드 및 카테고리 목록은 스크롤 뷰포트 안에 있는 행에 대해서만 실제 텍스트와 클릭 입력을 렌더링한다.
- 레시피 Def 목록도 현재 스크롤 영역에 있는 체크박스만 렌더링한다. 현재 화면 바깥의 항목은 행 높이만 계산하고 체크박스 GUI를 생성하지 않는다.
- Def별 검색 문자열과 표시 레이블, 모드별 선택 개수, 전체 선택 개수 및 현재 필터 결과를 캐시한다. 검색·모드·카테고리·선택 상태가 변경된 경우에만 필터 결과를 다시 만든다. DoWindowContents에서 LINQ로 전체 Def를 매 프레임 재필터링하거나 모드별 선택 개수를 다시 세지 않는다.
- 카테고리 트리는 게임 기본 TreeNode의 OpenMask 상태를 사용한다. 트리 스크롤 높이는 접기/펼치기가 바뀐 경우에만 다시 계산한다.
- 선택 카테고리 키 조회는 최상위 `categories` 리스트에서 `FirstOrDefault`로 하지 않는다. 모든 하위 카테고리를 포함해 한 번 만든 `categoryByKey` 인덱스를 사용하고, 선택한 항목의 전체 후손 레시피 집합을 필터에 적용한다. 하위 카테고리 행 클릭 시 선택 강조와 레시피 목록 필터가 모두 바뀌는지 확인한다.
- 카테고리 계층은 직접 재구성하지 말고 RimWorld 내장 `ThingCategoryNodeDatabase.RootNode`, `TreeNode_ThingCategory.ChildCategoryNodes`, `ThingCategoryDef.childCategories`, `childThingDefs`를 재사용한다. `ThingCategoryNodeDatabase.initialized`를 확인하고 게임 초기화가 만든 카테고리 트리를 기준으로 한다.
- 카테고리 필터에 필요한 레시피 연결은 선택창 생성 시 한 번만 `ThingDef -> 적격 RecipeDef` 인덱스로 구성한다. 각 내장 카테고리의 직접 `childThingDefs`와 자식 노드의 레시피 집합을 합산해 부모 카테고리가 하위 레시피를 포함하도록 한다. 매 UI 프레임마다 전체 RecipeDef나 ThingCategoryDef를 순회하지 않는다.
- 보이는 카테고리 목록은 접힘 상태가 바뀔 때만 재생성한다. 카테고리별 선택 개수는 최초 한 번 계산한 뒤 레시피 선택이 변경된 경우 해당 레시피가 속한 카테고리만 증감시킨다. 분류 없는 레시피는 별도 항목으로 표시한다.
- 검색, 모드/카테고리 필터, 전체/선택됨/선택 안 됨 필터를 결합한다. 선택 상태는 필터 변경으로 초기화하지 않는다.
- 그룹의 전체 선택/해제는 현재 화면에 필터링된 항목에만 적용한다.
- Def 선택 키는 packageId::defName을 사용한다. 기존 defName-only 키도 적용 판정에서 읽고 선택창 저장 시 안정 키로 변환한다.
- Mod Options의 `레시피 즉시 갱신` 버튼은 현재 설정으로 생성 RecipeDef를 교체하고 모든 ThingDef의 `allRecipesCached`를 무효화한다. 재시작 없이 이후 Bill 선택 목록에 반영한다. 기존 Bill은 삭제하거나 편집하지 않는다. 아직 이전 RecipeDef를 참조하는 활성 Bill은 `dictNo` 추적에 유지해 기존 Bill 삭제 기능이 계속 인식하도록 한다. 배율이나 대상을 해제하기 전에는 해당 변형을 사용하는 기존 Bill을 먼저 정리한다.
- 전역 옵션 `원본 작업 계획 설정 복사`는 기본값이 꺼짐이다. 켜져 있으면 명시적인 `레시피 즉시 갱신` 실행이 끝난 뒤, 현재 로드된 맵의 정착민 소유 `Building_WorkTable`만 순회한다. 각 제작대의 기존 원본 `Bill_Production`을 스냅샷으로 수집하고, 해당 제작대에서 사용할 수 있는 생성 RecipeDef마다 `Bill.Clone()`으로 작업 계획을 복제한다. 복제된 Bill의 `recipe`만 생성 RecipeDef로 바꾸고 `InitializeAfterClone()`을 호출한 뒤 같은 `BillStack`에 추가한다. 게임의 Clone 구현이 반복 방식·반복/목표 수량·재료 필터·작업자 제한·품질/내구도 범위·보관 설정 등 기본 Bill 설정을 복사하도록 한다. 생성 Def 초기화 단계에서는 실행하지 않는다.
- 복제 관계는 `BulkRecipeBillTracker : GameComponent`가 생성 Bill의 `GetUniqueLoadID()`에서 원본 Bill ID로 매핑해 저장한다. 저장/로드 후에도 같은 원본-복제 관계를 판정해 중복 생성을 막는다. 여러 원본 Bill이 동일 RecipeDef를 사용해도 Bill ID별로 별도 복제한다. 기존 복제 Bill을 다시 복제하지 않으며, 사용자가 편집한 복제 Bill은 절대 덮어쓰지 않는다. 이미 존재하지만 추적되지 않는 동일 생성 RecipeDef Bill은 복제본으로 채택해 덮어쓰지 않는다.
- 복제한 Bill은 원본 작업 계획 바로 아래에 생성 배율 순서로 배치한다. 원본 작업 계획, 기존 생성 작업 계획, 실행 중인 작업을 삭제하거나 수정하지 않는다. 원본 `Bill_Production`이 아닌 항목은 복제하지 않는다.

## 4. 구버전 설정 마이그레이션

구버전은 설정 최상위에 multipliers 및 enabledMultipliers 목록을 저장했다. 새 설정에서 presets가 비어 있는 상태로 이 두 키를 읽으면 이전 값을 기본 프리셋에 복사한다. 해당 기본 프리셋은 `allRecipes=true`, `allWorkbenches=true`로 생성해 구버전의 전역 배율 적용 동작을 유지한다.

기존 프리셋에 `recipeScopeInitialized`가 없으면 `recipeDefNames`가 비어 있는지로 전체/선택 레시피 모드를 한 번만 추론한다. 기존 프리셋이 제작대를 지정하지 않았지만 레시피는 지정했다면 모든 호환 제작대를 사용하도록 정규화한다. 기존 레시피·제작대 대상이 모두 비어 있었다면 미적용 상태를 유지한다. 새 프리셋은 선택 레시피 전용, 모든 호환 제작대 적용으로 시작한다.

기존 옵션의 max work cutoff, 품질 제품 생성, 모든 제품 동일 품질, 우클릭 메뉴, 상세 로그 설정 키는 유지한다. 구버전 키 또는 저장 데이터를 임의 삭제하거나 이름 변경하지 않는다.

## 5. 생성 레시피와 제작대 노출

- 대상은 원본과 동일하게 재료가 있고 제품이 하나인 적격 RecipeDef다.
- 최대 작업량 옵션이 켜져 있으면 원본 작업량과 배율 적용 후 작업량을 모두 검사한다.
- 품질 제품 포함 여부와 모든 제품 동일 품질 처리는 기존 전역 옵션을 유지한다.
- 변형 RecipeDef의 recipeUsers에는 해당 배율을 사용할 수 있는 제작대만 전달한다.
- ThingDef.AllRecipes 캐시에서 생성 레시피를 추가할 때 현재 ThingDef가 허용 제작대인지 확인한다.
- 우클릭 메뉴 경로에서도 현재 Building_WorkTable의 def를 확인한다.
- 동일 팩터의 대상 제작대 집합은 프리셋 처리 과정에서 합친다. 서로 다른 팩터는 별도의 변형 레시피다.
- 기본 생성은 게임 시작 시 실행한다. 실행 중 설정을 바꾼 경우 Mod Options의 `레시피 즉시 갱신` 버튼이 현재 생성 Def를 제거·재생성하고 모든 ThingDef의 `allRecipesCached`를 null로 설정한다. 이전 Def를 참조하는 활성 Bill은 자동 삭제하지 않으며, 갱신 대상에서 빠진 기존 Bill이 있다면 사용자가 먼저 정리하도록 안내한다.
- 대량 제작 명령 제거 기능은 버튼에 짧은 레이블을 사용하고 상세 대상 범위를 툴팁으로 설명한다. 클릭 시 즉시 삭제하지 말고 `Dialog_MessageBox.CreateConfirmation` 확인창을 표시한다. 실제 `Ad2.FindRecipesUses()` 재검색과 삭제는 사용자가 확인한 뒤 실행한다.
- 제거 대상은 현재 로드된 모든 Map의 정착민 소유 `Building_WorkTable`에 등록된 Bill 중 생성 대량 레시피를 사용하는 항목이다. 미로드 맵 또는 다른 소유권의 작업대까지 삭제한다고 안내하지 않는다.

## 6. 성능 및 안정성 주의

- 프리셋·Def 대상 목록을 매 틱 또는 UI 프레임마다 재생성하지 않는다.
- `Ad2.genRecipes()`는 생성 Def를 `DefDatabase<RecipeDef>`에 추가하므로 반드시 원본 `AllDefsListForReading`을 `ToList()`로 복사한 스냅샷을 순회한다. 원본 DB 목록을 `foreach`로 직접 열거하면서 같은 DB에 추가하면 `Collection was modified` 예외가 발생한다. `Ad2` 정적 초기화는 `ThingDef.AllRecipes` 패치를 통한 최초 조회 시점까지 지연될 수 있으므로 초기 로드만으로 이 경로가 검증됐다고 판단하지 않는다.
- 설정 전체 정규화는 로드·저장 시점에 수행하고 Def 생성 경로는 검증된 설정을 읽기 전용으로 사용한다.
- 대량 Def 선택 UI에서 필터는 선택 집합을 변경하지 않는다. 그룹 일괄 선택/해제만 현재 필터 결과를 대상으로 한다.
- 카테고리 필터는 게임 내장 ThingCategory 트리와 `childThingDefs` 인덱스를 재사용한다. 카테고리 목록, 선택 개수 및 펼침 상태의 파생 데이터는 변경 시점에만 갱신하고 매 프레임 전체 재계산하지 않는다.
- Def 식별에 defName 단독 키를 새로 도입하지 않는다. 모드 간 동명 Def 충돌을 방지하도록 packageId::defName을 유지한다.
- 미로드/삭제된 모드 Def가 저장 키에 남아도 게임을 중단하지 않는다.
- 레시피를 생성하지 않는 프리셋은 작업대·레시피 대상이 모두 비어 있고 모든 제작대도 꺼진 상태인지 확인한다.
- Harmony 패치의 대상 시그니처와 1.7 실제 참조 DLL 호환성은 CI 빌드 및 게임 내에서 별도 검증한다.

## 7. 빌드 기준

- 실제 프로젝트: Source/Ad2mod/Ad2mod.csproj
- 출력: 1.7/Assemblies/Ad2mod.dll
- 로컬 빌드: 저장소 루트 Build.bat
- 참조: RimWorld 1.7 게임 루트의 Assembly-CSharp.dll, UnityStubs.dll 및 Harmony 3.0의 0Harmony.dll
- CI는 RimWorldModBase/dll 참조 DLL을 체크아웃한 후 GameRoot와 HarmonyPath를 절대경로 MSBuild 속성으로 전달한다.
- 로컬 Build.bat의 상대경로는 모드 루트 기준이며 csproj의 GameRoot는 프로젝트 디렉터리 기준으로 계산한다.
- 참조 DLL, bin, obj, PDB, 로그는 커밋하지 않는다. 기존 출력 위치의 모드 DLL만 반영한다.
- GitHub Actions가 실제로 성공한 뒤에만 CI 빌드 성공으로 기록한다. CI 컴파일과 게임 실행 테스트를 구분한다.

## 8. 문서·번역·출처

- README.md는 한국어·영어·프랑스어·독일어·중국어 간체 상세 설명서로 연결한다.
- UI 문자열은 Languages/Korean, English, French, German, ChineseSimplified에 제공한다.
- 지원 언어 또는 기능이 달라지면 About 및 각 언어 설명서를 함께 갱신한다.
- 원본 저작권 및 MIT 조건을 LICENSE.md에서 유지한다.
- 원본: https://github.com/Lowlofir/BulkRecipeGenerator
- 후속 작업: https://github.com/emipa606/BulkRecipeGenerator
- 별도 Lilly Edition: https://github.com/RimWorldLilly/BulkRecipeGenerator

## 9. 검증 상태

작업 중에는 완료 여부를 실제 검사와 일치시킨다.

- [ ] .NET 10 Release CI 빌드 성공 확인
- [ ] 1.7/Assemblies/Ad2mod.dll 생성·반영 확인
- [ ] 구버전 전역 배율 설정의 기본 프리셋 마이그레이션 확인
- [ ] 프리셋별 배율 활성/비활성 및 복제·순서·삭제 확인
- [ ] 새 프리셋의 지정 레시피 전용 기본값과 모든 레시피 전환, 빈 선택 시 미생성 동작 확인
- [ ] 기존 `recipeDefNames`/`workbenchDefNames` 조합이 이전 대상 동작으로 복원되는지 확인
- [ ] 제작대만 선택, 레시피만 선택, 두 대상 AND, 모든 제작대 동작 확인
- [ ] 동일 레시피·배율을 요청하는 프리셋의 대상 합집합 및 중복 Def 방지 확인
- [ ] 다른 모드의 동명 Def 및 저장 키 안정성 확인
- [ ] 제작대 선택창에 `Building_WorkTable` 계열만 표시되고 비제작대 저장 키가 정리되는지 확인
- [ ] 검색·모드·카테고리·선택 상태 필터와 그룹/현재 표시 항목 일괄 선택·해제 확인
- [ ] Bill 목록과 원본 우클릭 메뉴가 선택 제작대에서만 변형 레시피를 노출하는지 확인
- [ ] 저장/로드 및 기존 Bill 제거 옵션 확인
- [ ] 레시피 즉시 갱신 버튼으로 현재 프리셋 반영, 중복 Def 방지, 모든 제작대 캐시 무효화 확인
- [ ] 갱신 전부터 존재한 Bill이 자동 삭제되지 않고 생성 레시피 사용 Bill로 계속 식별되는지 확인
- [ ] 원본 작업 계획 설정 복사 옵션이 기본 꺼짐이며, 꺼진 상태에서는 BillStack이 변경되지 않는지 확인
- [ ] 옵션을 켜고 즉시 갱신하면 원본 Bill의 반복 모드/수량/재료 필터/작업자 제한/품질·내구도/보관 설정이 각 사용 가능한 배율 레시피로 복제되는지 확인
- [ ] 동일 레시피에 서로 다른 원본 Bill이 여러 개 있을 때 각 Bill 설정이 별도로 복제되는지 확인
- [ ] 갱신 반복 및 저장/로드 후에도 중복 복제가 발생하지 않고, 사용자가 수정한 생성 Bill이 덮어써지지 않는지 확인
- [ ] 원본 Bill이 없는 제작대와 해당 제작대에서 사용할 수 없는 생성 레시피에는 Bill이 추가되지 않는지 확인
- [ ] 복제 기능이 게임 시작 시 정적 Def 생성 단계에서 실행되지 않고, 명시적인 즉시 갱신에서만 실행되는지 확인
- [ ] 실제 RimWorld 1.7에서 모드 로드, Mod Options UI 및 게임 내 Bill 기능 확인

코드 검토, CI 컴파일 및 실제 RimWorld 게임 테스트는 서로 다른 검증 단계다. 실행하지 않은 게임 내 검증은 완료로 표시하지 않는다.
