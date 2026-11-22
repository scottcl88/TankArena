package main

import (
	"fmt"
	"runtime"
)

func main() {
	fmt.Printf("TankArena (%s/%s)\n", runtime.GOOS, runtime.GOARCH)
}
