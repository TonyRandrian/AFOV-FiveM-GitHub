@echo off
pushd Client
dotnet publish -c Release
popd

pushd Server
dotnet publish -c Release
popd

rmdir /s /q dist
mkdir dist

copy /y fxmanifest.lua dist
copy /y config.json dist
copy /y body-part.json dist
copy /y damage-sources.json dist
copy /y restrictions.json dist
copy /y animations.json dist
copy /y consumables.json dist
copy /y gauge-restrictions.json dist
copy /y characteristics.json dist
copy /y mobility.json dist

xcopy /y /e Client\bin\Release\net452\publish dist\Client\bin\Release\net452\publish\
xcopy /y /e Server\bin\Release\netstandard2.0\publish dist\Server\bin\Release\netstandard2.0\publish\