using System.Linq;

namespace Drawdown
{
    /// <summary>
    /// Somebody who stayed in Old Pell on the night of October 23, 1954. The town believes that there was nobody.
    /// What they say are lines from Edgar Lee Masters, Spoon River Anthology (1915): the dead of another small town.
    /// </summary>
    public sealed class Lost
    {
        public static readonly Lost[] All =
        {
            new Lost("The Drowned 1", "TOM HADLEY", "TomHadley", "IT IS A BOAT LONGING FOR THE SEA, AND YET AFRAID."),
            new Lost("The Drowned 2", "RUTH VANCE", "RuthVance", "YOU CANNOT SPEAK. YOU DO NOT NEED TO SPEAK."),
            new Lost("The Drowned 3", "DOCTOR WREY", "DrWrey", "I WENT UP AND DOWN THE STREETS, HERE AND THERE, BY DAY AND NIGHT."),
            new Lost("The Drowned 4", "EDITH MARSH", "EdithMarsh", "WHERE IS MY BOY, MY BOY, IN WHAT FAR PART OF THE WORLD?"),
            new Lost("The Drowned 5", "JONAS KLINE", "JonasKline", "THERE WOULD BE A KNOCK AT THE DOOR, AND I WOULD ARISE AT MIDNIGHT AND GO TO THE SHOP."),
            new Lost("The Drowned 6", "NORA BRANDT", "NoraBrandt", "WE, THE MEMORIES, STAND HERE FOR OURSELVES ALONE, FOR NO EYE MARKS US."),
            new Lost("The Drowned 7", "WALT DECKER", "WaltDecker", "SOMETHING OUTSIDE MYSELF DREW ME DOWN. MY OWN STRENGTH NEVER FAILED ME."),
            new Lost("The Drowned 8", "AGNES VOSS", "AgnesVoss", "AND STILL I LAY, HEARING THE TICK OF THE CLOCK."),
            new Lost("The Drowned 9", "PERCY FARROW", "PercyFarrow", "DO THE BOYS AND GIRLS STILL GO TO SIEVER'S FOR CIDER?"),
            new Lost("The Drowned 10", "LENA HOLLIS", "LenaHollis", "HAVE YOU SEEN, WALKING THROUGH THE VILLAGE, A MAN WITH DOWNCAST EYES AND HAGGARD FACE?"),
            new Lost("The Drowned 11", "HENRY STOLL", "HenryStoll", "IT WAS MIDNIGHT, AND NOT A SOUL WAS ABROAD."),
            new Lost("The Drowned 12", "IRIS PELL", "IrisPell", "NOR EVEN, AT LAST, THE VOICE THAT I SHOULD HAVE KNOWN."),
            new Lost("The Drowned 13", "DELIA CRANE", "DeliaCrane", "A HOODED FIGURE, SHRIVELED UNDER A FLOWING CLOAK."),
            new Lost("The Drowned 14", "SOMEBODY", "Nobody", "LISTEN TO THE STORY OF THE UNKNOWN, WHO LIES HERE WITH NO STONE TO MARK THE PLACE."),
            new Lost("The stag", "CAL HOLLIS", "CalHollis", "I WINGED MY BIRD, THOUGH HE FLEW TOWARD THE SETTING SUN. BUT JUST AS THE SHOT RANG OUT"),
            new Lost("The hill behind Holt's", "AUGUST SIEVER", "AugustSiever", "BUT HERE UNDER THE APPLE TREE I LOVED AND WATCHED AND PRUNED WITH GNARLED HANDS.")
        };

        /// <summary>What it is called in the street, what they were called, their voice, and what it says.</summary>
        public readonly string Key, Name, Cue, Words;

        Lost(string key, string name, string cue, string words)
        {
            Key = key;
            Name = name;
            Cue = cue;
            Words = words;
        }

        /// <summary>What Odell knows about them.</summary>
        public string Node => "Lost" + Cue;

        public static Lost Of(string mortal) => All.FirstOrDefault(l => l.Key == mortal);
        public static Lost On(SoundCue cue) => cue == null ? null : All.FirstOrDefault(l => l.Cue == cue.name);
    }
}
