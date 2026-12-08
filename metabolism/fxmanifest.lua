fx_version 'bodacious'
game 'gta5'

ui_page 'UI/dist/index.html'

file 'Client/bin/Release/**/publish/*.dll'

files {
    'config.json',
    'UI/dist/index.html',
    'characteristics.json',
    'mobility.json',
    'UI/dist/**/*'
}

client_script 'Client/bin/Release/**/publish/*.net.dll'
server_script 'Server/bin/Release/**/publish/*.net.dll'

author 'You'
version '1.0.0'
description 'Example Resource from C# Template'