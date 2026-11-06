namespace QBTemplate.Class
{
    // DataGridのグループを全て展開／折りたたむ要求。
    // 同じ値の要求でも毎回新しいインスタンスとして発行することで、
    // プロパティ変更通知を必ず起こし、手動でグループを開閉した後でも確実に反映させる。
    public sealed class GroupExpandRequest
    {
        public bool IsExpanded { get; }

        public GroupExpandRequest(bool isExpanded)
        {
            IsExpanded = isExpanded;
        }
    }
}
