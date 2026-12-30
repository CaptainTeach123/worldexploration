#nullable enable
namespace LongNight.Rules
{
    /// <summary>What people in the world say when they first meet each calling.</summary>
    public static class Greetings
    {
        /// <summary>Null when this person has nothing particular to say to that calling.</summary>
        public static string? For(string person, CallingId calling)
        {
            switch (person)
            {
                case "warden_captain":
                    switch (calling)
                    {
                        case CallingId.Soldier: return "You did as you were ordered. I gave the order. If one of us has to carry it, let it be me.";
                        case CallingId.Merchant: return "Your name is on the contract. I would have come looking for you, if you had not come here first.";
                        case CallingId.Farmer: return "Low Aske? We stopped patrolling that far out. I am sorry. We should have said so.";
                        case CallingId.Cook: return "You fed them, the night before. I remember. It was the last time I saw anyone in this city laugh.";
                        default: return null;
                    }
                case "innkeep":
                    switch (calling)
                    {
                        case CallingId.Cook: return "Your apron is still on the hook. The new one burns the barley. Bring the boy home and I will burn hers.";
                        case CallingId.Merchant: return "Corvin’s partner. Your coin is good here. I will not say more than that.";
                        case CallingId.Soldier: return "Tam drank at that end. I still pour one, some nights. It is always gone by morning.";
                        default: return null;
                    }
                case "apothecary":
                    switch (calling)
                    {
                        case CallingId.Farmer: return "You have earth under your nails, so you will know yarrow from hemlock. Bring me what you find. The road grows better than my garden.";
                        case CallingId.Cook: return "Garlic, salt, a hot bowl. Half my trade is only your trade with longer words.";
                        default: return null;
                    }
                case "smith":
                    switch (calling)
                    {
                        case CallingId.Soldier: return "Gave back the badge and kept the bow. Good. Badges never stopped a hound.";
                        case CallingId.Merchant: return "I know that look. You are about to tell me my own prices.";
                        default: return null;
                    }
                case "prior":
                    switch (calling)
                    {
                        case CallingId.Merchant: return "He speaks of you. Not with anger. I thought you would want to know that before you went in.";
                        case CallingId.Soldier: return "There is a man who stands at our gate each night and asks to be let in. We have not. Do you know his name?";
                        case CallingId.Farmer: return "The field rolls. Yes. Sit first. You will want to be sitting.";
                        case CallingId.Cook: return "He has eaten nothing since he came. He asks whether you have brought the barley.";
                        default: return null;
                    }
                default: return null;
            }
        }
    }
}
