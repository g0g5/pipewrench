// Created by  0.0

$modelname "mug.mdl"

$bodygroup "part"
{
	studio "cup.smd"
}

$lod 15
{
	replacemodel "cup.smd" "cup_lod1.smd"
	nofacial
}

$illumposition 0 0 0

$cdmaterials "props"

$cbox 0 0 0 0 0 0

$bbox 0 0 0 0 0 0

$definebone "root" "" 0 0 0 0 0 0 0 0 0 0 0 0


$animation "idle" "mug_anims\idle.smd" {
	fps 24
}

$sequence "idle" {
	"idle"
	fadein 0
	fadeout 0
}
