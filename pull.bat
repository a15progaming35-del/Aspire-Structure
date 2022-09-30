rem NoFx Production Compiling
echo off

cls

    cd resources/[scripting]
    git pull
    echo scripting pulled!
    cd ..

    cd [mapping]/
    git pull
    echo mapping pulled!
    cd ..

    cd [modeling]/
    git pull
    echo modeling pulled!
    cd ..

	echo Done!
    cd ..

pause