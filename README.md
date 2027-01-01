# SimpleMMD

VRChat의 MMD 월드에서 의상과 액세서리를 계속 조작하면서 월드가 얼굴 표정을 제어하도록 설정하는 Unity 도구입니다. Modular Avatar와 NDMF를 사용합니다.

**1.0.1** · [변경 이력](CHANGELOG.md) · [MIT License](LICENSE)

## 설치

Unity 2022.3.22f1, VRChat Avatars SDK 3.10.6, Modular Avatar 1.20.2, NDMF 1.15.4에서 확인했습니다. 다른 버전에서는 별도 확인이 필요합니다.

1. VRChat 아바타 프로젝트에 Modular Avatar와 NDMF가 설치되어 있는지 확인합니다.
2. 아래 설치 방식 중 **하나만** 선택하세요. 전환 전에는 프로젝트를 백업하고 직접 만든 프리셋을 `Assets/SimpleMMD` 밖으로 옮긴 뒤 기존 설치를 제거하세요.
   - **VCC** — Settings → Packages → Add Repository에 `https://ori-tree.github.io/SimpleMMD/index.json`을 등록하고 Manage Project에서 SimpleMMD를 추가합니다. Modular Avatar 저장소도 필요합니다.
   - **Unity** — [Releases](https://github.com/ori-tree/SimpleMMD/releases)에서 `SimpleMMD-1.0.1.unitypackage`를 받아 전체를 가져옵니다.
   - **소스** — `Assets/SimpleMMD` 폴더와 `Assets/SimpleMMD.meta`를 프로젝트의 Assets에 복사합니다. 하위 .meta 파일을 모두 유지하세요.
3. 아바타 복제본에서 시작합니다. Modular Avatar의 MMD World Support를 켜고 아바타 바로 아래 빈 오브젝트에 **Simple MMD → Avatar MMD Setup**을 추가합니다. 루트에 직접 추가할 수도 있습니다. 활성 설정은 하나만 둡니다.

## 표시 언어

Avatar MMD Setup과 Preset 인스펙터 상단의 **Language**에서 Auto, English, 日本語 중 선택합니다. Auto는 Unity Editor가 일본어일 때 일본어를 표시하고 그 외에는 영어를 사용합니다. 두 화면은 선택을 공유하며 사용자별 EditorPrefs에 저장합니다. 버튼과 섹션 이름은 가이드와 일치하도록 영어로 유지합니다.

## Marycia 기본형 설정

**Preset**에서 `Marycia`을 선택하고 아래 순서로 확인합니다. 커스텀 아바타에서는 메시와 FX 이름이 달라질 수 있습니다.

| 단계 | 확인할 내용 |
| --- | --- |
| 00 Write Defaults | 이미 필요한 상태가 On이면 건너뜁니다. 기본형에서 변환이 필요하면 **All Assigned**를 선택하고 **Create and Apply WD On Copies**를 누릅니다. |
| 01 Face Setup | **Face Mesh**가 얼굴 렌더러인지 확인합니다. 비어 있으면 **Detect**를 누르거나 직접 지정합니다. |
| 02 FX Layers in MMD | `FaceSetGesture`와 `Lipsync On`은 **Mute**, `Face_Ahoge`는 **Keep**으로 설정합니다. 의상 레이어는 그대로 둡니다. |
| 03 MMD Expression Editor | **Generate Expressions**와 47개 항목을 확인합니다. **Issues**로 누락된 입력을 찾고 **Preview**로 표정을 확인합니다. |
| Check Setup | 오류를 해결한 뒤 일반 상태, 춤 진입, 춤 중 의상 변경, 퇴장 후 손 표정 복귀를 확인합니다. |

**WD 복사 버튼은 씬의 컨트롤러 연결을 변경합니다.** 저장된 컨트롤러를 기준으로 Assets에 복사본을 만들고 연결한 뒤 Copy Scope를 Preserve로 바꿉니다. 기본 옵션은 WD 태그를 존중하고 Direct Blend Tree를 건너뜁니다. Undo로 연결을 되돌려도 생성 파일은 남습니다. 빌드 중에는 WD를 자동 변환하지 않습니다.

## 표정과 FX 편집

- **Mute**는 MMD 중 해당 레이어의 가중치를 0으로, 퇴장 시 1로 설정합니다. 가중치가 동적으로 변하는 레이어는 주의하세요. **Keep**은 MMD 중에도 유지합니다. 목록에서 빼면 MA의 기본 처리에 맡깁니다.
- 기존 표정은 **Replace Existing**을 켠 경우에만 교체합니다. **Source** 옆의 +로 두 번째 입력을 추가합니다. 생성에는 읽기 가능한 메시와 양수 가중치의 단일 프레임 입력이 필요합니다.
- **Preview**는 편집 중인 얼굴에 일시적으로 적용됩니다. **Stop Preview**로 종료합니다. 다른 애니메이션 프리뷰가 실행 중이면 먼저 종료하세요.
- 프리셋을 불러오면 표정과 FX 설정이 아바타에 복사됩니다. 얼굴과 WD 연결은 유지됩니다. **Modified**는 로컬 변경이 있다는 뜻입니다. **Reload Preset**은 다시 불러오고 **Save Preset**은 현재 프리셋을 덮어씁니다. 다른 아바타의 로컬 설정은 바뀌지 않습니다. 기본 프리셋을 수정하려면 **Save As**로 저장하세요.

## WataOfuton MMDSetup에서 가져오기

원래 얼굴과 기존 MMDSetup 하나가 연결된 상태에서 **Advanced → Import MMDSetup**을 실행합니다. 기존 매핑과 현재 FX 목록을 새 프리셋으로 저장합니다. 2025.02.11 형식은 원본 메시의 셰이프 순서가 필요합니다. 2026.02.26 형식은 저장된 이름을 우선합니다.

가져온 결과를 확인한 후 복제본에서 기존 MMDSetup과 FX 전체를 끄는 별도 컨트롤러를 비활성화하세요. MA의 MMD World Support는 유지합니다.

## 문제 해결

- **의상이 초기화될 때** 기존 FX 전체 비활성화 설정이나 의상 레이어의 Mute 여부를 확인합니다.
- **표정이 움직이지 않을 때** 빌드 사본에서 아바타 루트 바로 아래 `Body`에 대상 셰이프가 있는지 확인합니다. 기존 동명 오브젝트는 빌드 사본에서 `Body_Original` 계열 이름으로 변경됩니다. 얼굴 부모의 활성화나 위치를 애니메이션으로 제어하면 이동이 차단될 수 있습니다.
- **일반 스테이션에서 표정이 멈출 때** Mute 목록이 있으면 MA 감지와 함께 `InStation && !Seated`도 사용합니다. 비착석 스테이션을 MMD로 오인할 수 있습니다.

Marycia 기본형에서 Unity Play로 47개 표정의 개별 입력과 반복 진입·종료를 확인했습니다. 실제 월드의 표정과 퇴장 동작, 다른 아바타에서의 호환성은 별도 확인이 필요합니다.

## 라이선스

SimpleMMD 자체 코드와 직접 작성한 설정은 [MIT](LICENSE)로 배포합니다. 저작권자는 [ori-tree](https://github.com/ori-tree)입니다.

Marycia 프리셋에는 표정 이름과 조합 값, FX 레이어 이름만 담았습니다. 아바타 모델, 컨트롤러, 외부 도구는 포함하지 않습니다.

## 참고한 프로젝트와 도구

- [Modular Avatar](https://github.com/bdunderscore/modular-avatar)의 MMD World Support와 FX 레이어 병합 방식을 참고했습니다.
- [NDMF](https://github.com/bdunderscore/ndmf)의 빌드 파이프라인과 Animator API를 사용해 빌드 사본에 변경을 적용합니다.
- [WataOfuton MMDSetup](https://booth.pm/ja/items/5527563)의 대상 표정 목록과 매핑 해석 방식을 참고했습니다. 원본은 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)입니다.
- WD 복사 기능은 [VRLabs Avatars 3.0 Manager](https://github.com/VRLabs/Avatars-3.0-Manager)의 동작을 참고해 독립 구현했습니다.
