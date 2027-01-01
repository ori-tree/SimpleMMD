# 변경 이력

## 1.0.1

- Save Face Mesh Copy를 Advanced로 옮기고 Import MMDSetup과 함께 한 줄 안내를 추가했습니다.
- MMD Expression Editor의 목록을 MMD Target, Status, Source 순으로 정렬했습니다. 긴 이름은 마우스를 올려 확인할 수 있습니다.
- Language에서 Auto, English, 日本語를 선택할 수 있습니다. 안내와 확인 문구에 일본어를 추가하고 좁은 인스펙터의 표정 요약을 개선했습니다.
- 프리셋과 설정 단계에 영어 안내를 추가하고 다시 불러오기 버튼을 Reload Preset으로 변경했습니다.
- Advanced에서 버전을 확인할 수 있습니다. WD 복사 실패 시 인스펙터에도 오류를 표시합니다.

## 1.0.0

unitypackage와 VPM 패키지를 제공합니다. 실제 월드에서의 최종 검증은 진행 전입니다.

- Avatar MMD Setup에서 얼굴 지정, FX 레이어 선택, 표정 편집과 설정 검사를 지원합니다.
- 표정과 FX 설정을 하나의 프리셋으로 저장합니다. Marycia를 포함합니다.
- MMD Expression Editor에서 기존 표정을 유지하거나 최대 두 입력을 조합하고 Scene View에서 미리 볼 수 있습니다.
- NDMF 빌드 사본에서 얼굴 경로를 정리하고 표정을 생성합니다. MA 감지에 비착석 스테이션 감지를 추가했습니다.
- Write Defaults 전환은 사용자가 명시적으로 생성한 컨트롤러 복사본에 적용합니다.

### 개발판에서 이전할 때

이전 SimpleMMD 매핑 에셋은 호환되지 않습니다. 설정을 백업하고 새 프리셋을 적용한 뒤 FX 목록을 확인하세요. 개발판의 자동 WD 변환은 제거됐습니다. 필요한 경우 복사본을 직접 적용하세요.
