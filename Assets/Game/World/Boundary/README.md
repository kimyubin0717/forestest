# 외곽 경계와 지평선

씬의 World Boundary and Horizon 및 WorldBoundaryAndHorizon.prefab에서 수정합니다.

- Invisible Perimeter: 14개의 Renderer 없는 BoxCollider. 남쪽은 마을 바깥 Z=-105에서 제한합니다. 숲·농장·광산 전체를 한 경계로 감싸며, 구역 사이에 벽을 만들지 않습니다.
- 벽의 높이: Y=-50~150, 두께 2m. 모서리는 겹쳐 틈을 없앴습니다.
- Distant Horizon - Visual Only: 기존 지형 바깥으로 잔디가 이어지는 원경. 충돌은 없습니다. 기존 잔디 재질을 공유해 사계절 재질 교체에 함께 반응합니다.
- 남쪽의 사용하지 않는 길 연장만 잔디로 덮었습니다. 플레이 가능한 지형, 나무, 농작물, 광산 및 마을 장식은 보존했습니다.

외곽 벽에 닿으면 ForestBoundaryReturn이 다음 LateUpdate에 마을 중앙 안전 지점(0,1.12,-8)으로 이동시킵니다. 일반 울타리·건물 충돌에는 작동하지 않습니다. 복귀 위치는 씬의 Village Center Return Point로 조정합니다.
