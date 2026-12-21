import type {CategoryAttribute,CategoryConfigurationResponse} from '@/types/category-configuration';
export type AuthoringCategory={id:string;parentId:string|null;name:string;custom:boolean;attributes:CategoryAttribute[]};
export function authoringCategories(config:CategoryConfigurationResponse):AuthoringCategory[]{
 const flatten=(nodes:CategoryConfigurationResponse['taxonomy']):AuthoringCategory[]=>nodes.flatMap(node=>[{id:node.id,parentId:node.parentId,name:node.name,custom:false,attributes:node.attributes},...flatten(node.children)]);
 return [...flatten(config.taxonomy),...config.configuration.customCategories.map(node=>({id:node.id,parentId:node.parentCustomCategoryId??node.parentCategoryId,name:node.name,custom:true,attributes:[]}))];
}
export function categoryAncestry(categories:AuthoringCategory[],id:string):AuthoringCategory[]{
 const nodes=new Map(categories.map(node=>[node.id,node])),seen=new Set<string>(),result:AuthoringCategory[]=[];
 let node=nodes.get(id);while(node&&!seen.has(node.id)){seen.add(node.id);result.push(node);node=node.parentId?nodes.get(node.parentId):undefined;}
 if(node)throw new Error('Category hierarchy needs correction before authoring.');return result;
}
export function authoringAttributes(config:CategoryConfigurationResponse,id:string):CategoryAttribute[]{
 const chain=categoryAncestry(authoringCategories(config),id),ids=new Set(chain.map(node=>node.id));
 const custom:CategoryAttribute[]=config.configuration.customAttributes.filter(field=>ids.has(field.categoryId??'')||ids.has(field.customCategoryId??'')).map(field=>({...field,source:'seller'}));
 const result=[...chain.slice().reverse().flatMap(node=>node.attributes),...custom];
 return result.filter((field,index)=>result.findIndex(other=>other.id===field.id)===index);
}
export function resolveAuthoringCategory(config:CategoryConfigurationResponse,category:string,subcategory:string,selectedId?:string){
 const all=authoringCategories(config);if(selectedId){const exact=all.find(node=>node.id===selectedId);if(exact)return exact;}
 const matches=all.filter(node=>node.name===(subcategory||category)&&categoryAncestry(all,node.id).at(-1)?.name===category);
 if(matches.length>1)throw new Error('Choose this category again using its saved identifier. Its name is shared by more than one category.');return matches[0];
}
