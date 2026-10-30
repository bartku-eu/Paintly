# Tools

ITool jest wspólnym kontraktem narzędzi. Każde narzędzie implementuje cykl Begin/Move/End/Cancel i korzysta z ToolContext. Krzywa oraz wielokąt zachowują stan między kolejnymi kliknięciami; dane są rasteryzowane po zatwierdzeniu. Narzędzia nie zależą od kontrolek UI.
