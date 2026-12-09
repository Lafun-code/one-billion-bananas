# Unity MCP Kurulumu

Paket: **MCP for Unity** (CoplayDev) `v10.3.0`
`Packages/manifest.json` → `"com.coplaydev.unity-mcp": "https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0"`

Claude Code bağlantısı projenin kökündeki `.mcp.json` dosyasında:
```json
{ "mcpServers": { "UnityMCP": { "type": "http", "url": "http://localhost:8080/mcp" } } }
```

## Her oturumda
1. Unity'de projeyi aç
2. `Window > MCP for Unity` → **Start Server** (HTTP, port 8080)
3. Claude Code'u proje klasöründe başlat → `UnityMCP` bağlı olmalı

## Sorun giderme
- Bağlanmıyorsa: MCP for Unity penceresinde server çalışıyor mu, port 8080 mi?
- Bağlantı kopması domain reload (script derleme) sırasında normal, birkaç saniye bekle.
- `uv` gerekli (kurulu: Python311/Scripts/uv).

## Blender köprüsü (2026-12-09)
- MCP for Unity'nin `blender_bridge` aracı Blender'a doğrudan bağlanır (127.0.0.1:9876); Claude'a ayrıca Blender MCP sunucusu eklemeye gerek yok.
- Kurulum: `uvx mcp-for-blender install-addon` → Blender'da *Interface: MCP for Blender*'ı aç → 3D görünüm `N` paneli → **Start MCP Server**.
- Blender Lab'ın resmi **MCP** eklentisini kapalı tut: aynı portu kapıyor, protokolü farklı, komutlar zaman aşımına düşüyor.
- glb importu için Unity'de **glTFast** paketi gerekli. Kullanım örneği: [[Tech/Muz Modeli]].
