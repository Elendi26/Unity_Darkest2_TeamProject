public interface IInventoryUseHandler
{
	// 버튼에 띄울 글자
	string UseLabel { get; }

	// 이 아이템을 맡는지 (안 맡으면 원래 '사용' 으로)
	bool Handles(CItemDataBase item);
	bool CanUse(int index);
	void Use(int index);
}
