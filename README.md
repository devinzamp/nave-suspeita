# Nave Suspeita — jogo de dedução social (Unity, IL2CPP iOS)

Jogo original inspirado no gênero de dedução social espacial: 1 jogador + 7 bots,
1 sabotador, tarefas, abates, denúncia de corpo, reunião com votação e
condições de vitória. Assets 100% originais gerados por código (robôs
astronautas, nave em grade de salas). Sem assets, nomes ou mapas de terceiros.

## Estrutura

- `Assets/Scripts/` — gameplay completo (bootstrap monta a partida por código)
- `Assets/Editor/BuildScript.cs` — build iOS IL2CPP
- `.github/workflows/build-ios.yml` — GitHub Actions: Unity -> Xcode -> `.ipa` sem assinatura

## Gerar o IPA no GitHub

1. Crie um repositório no GitHub e suba esta pasta (`nave-suspeita/`).
2. Ative a licença Unity Personal no seu computador (Windows ou Mac):
   instale o Unity Hub, entre com a conta Unity, vá em
   `Preferences > Licenses > Add > Get a free personal license` e localize
   o arquivo gerado: Windows `C:\ProgramData\Unity\Unity_lic.ulf`,
   Mac `/Library/Application Support/Unity/Unity_lic.ulf`.
   A ativação manual por arquivo `.alf` não funciona mais para licenças
   Personal (a Unity restringe ativação offline a Enterprise/Industry).
3. Em Settings -> Secrets and variables -> Actions, crie:
   - `UNITY_LICENSE` (conteúdo do arquivo .ulf)
   - `UNITY_EMAIL` (e-mail da conta Unity)
   - `UNITY_PASSWORD` (senha da conta Unity)
4. Rode o workflow **Build iOS IPA (Nave Suspeita)** em Actions
   (ou faça push na `main`). Ao final, baixe o artefato `NaveSuspeita-ipa`.
5. O IPA sai sem assinatura: reassinie com ESign/Feather usando seu
   certificado e instale no iPhone.

## Depois do build: dump.cs do seu próprio jogo

Com o IPA gerado, o Devin roda o REA e entrega o `dump.cs` completo
(classes, fields com offset, métodos com RVA):

```bash
python3 ~/workspace/tools/rea/make_unity_dump.py NaveSuspeita.ipa ~/workspace/il2cpp-dump
```

## Controles

- Mover: WASD/setas ou joystick de toque (metade esquerda da tela)
- USAR: iniciar tarefa perto de uma estação
- ABATER: sabotador perto de um tripulante
- DENUNCIAR: perto de um corpo, abre a reunião de votação
