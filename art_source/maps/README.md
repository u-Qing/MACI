# 主題地圖的產圖程式（擴充版）

五關的場地、城市背景與掩體都由這裡的 Python 程式畫出，過程中由 AI 協助製作。

- `common/`：共用零件（城市、掩體、場地）。
- `levelN/`：每一關的場地 `level.py`、背景 `city.py`、掩體位置與破洞座標。
- `to_unity.py`：把產出的圖切塊，轉成 `Data/Maps/levelN_theme.json`、`Art/Game/Maps/levelN/theme`、`Resources/CityN` 與關卡縮圖。

程式內的路徑是產圖時的工作資料夾，換電腦要改。
