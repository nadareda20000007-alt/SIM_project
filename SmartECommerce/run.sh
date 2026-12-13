#!/bin/sh
# Usage: ./run.sh [Main|BSTTest|StoreTest]   (default Main)
mkdir -p out && javac -d out src/*.java && java -cp out "${1:-Main}"
